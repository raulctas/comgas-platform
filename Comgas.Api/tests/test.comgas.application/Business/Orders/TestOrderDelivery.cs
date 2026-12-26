using System.Text.Json;
using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Orders.Events;
using Comgas.Application.Business.Orders.Management;
using Comgas.Application.Business.Security;
using Comgas.Application.Tests.Business.Contracts;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;
using Comgas.Domain.Emails;
using Comgas.Domain.Orders;
using Comgas.Domain.Users;
using Moq;

namespace Comgas.Application.Tests.Business.Orders;

[TestClass]
public sealed class TestRegisterOrderDeliveryCommandHandler : CommandHandlerTesterBase<RegisterOrderDeliveryCommandHandler>
{
    private readonly Order _order = OrderEmailSamples.Order(refills: 1);
    private readonly Cylinder _empty = Cylinder.Register("VACIO-1", 10, 12.5m);

    public TestRegisterOrderDeliveryCommandHandler()
    {
        OrderEmailSamples.Set(_order, nameof(Order.Status), OrderStatus.ReadyForPickup);
        OrderEmailSamples.Set(_order, nameof(Order.ProtectedPickupCode), "cifrado");
        _empty.AssignTo(_order.ContractId, null);
        GetMock<ISecretProtector>().Setup(protector => protector.Unprotect("cifrado")).Returns("CG1.contenido.x.ABC234");
        GetMock<IOrderRepository>().Setup(orders => orders.FindByReservationCode(_order.ReservationCode, CancellationToken)).ReturnsAsync(_order);
        GetMock<IContractRepository>().Setup(contracts => contracts.GetById(_order.ContractId, CancellationToken)).ReturnsAsync(ContractSamples.Family());
        GetMock<ICylinderRepository>().Setup(cylinders => cylinders.GetHeldBy(_order.ContractId, CancellationToken)).ReturnsAsync([_empty]);
        GetMock<ICylinderRepository>().Setup(cylinders => cylinders.FindBySerialNumber(It.IsAny<string>(), CancellationToken)).ReturnsAsync((Cylinder?)null);
        GetMock<ICatalogReadRepository>();
        GetMock<IUserRepository>().Setup(users => users.GetNames(It.IsAny<IReadOnlyCollection<Guid>>(), CancellationToken)).ReturnsAsync(new Dictionary<Guid, string>());
    }

    private RegisterOrderDeliveryCommand Command => new()
    {
        ReservationCode = _order.ReservationCode.Value,
        VerificationCode = "abc234",
        DeliveredCylinders = [new() { SerialNumber = "lleno-1", GrossWeightKilograms = 22.5m, TareWeightKilograms = 12.5m }],
        ReturnedCylinderSerialNumbers = ["vacio-1"],
        ChecksConfirmed = true,
        RowVersion = _order.RowVersion,
    };

    [TestMethod]
    public async Task ANewCylinderIsRegisteredWithItsTareAndTheOrderIsDelivered()
    {
        var detail = await Sut.Handle(Command, CancellationToken);

        Assert.AreEqual(OrderStatus.Delivered, detail.Status);
        Assert.AreEqual(Now, _order.DeliveredAt);
        GetMock<ICylinderRepository>().Verify(cylinders => cylinders.Insert(It.Is<Cylinder>(cylinder => cylinder.SerialNumber == "LLENO-1" && cylinder.ContractId == _order.ContractId)), Times.Once);
        VerifyCommitted();
        Assert.AreEqual(ComgasErrors.OrderAlreadyDelivered, await Fails(Command));
    }

    [TestMethod]
    public async Task WhoeverIsNotInTheOrderIsWrittenDown()
    {
        await Sut.Handle(Command with { Collector = new() { FullName = " Otra Persona ", NationalId = "87020254321" } }, CancellationToken);

        Assert.AreEqual(("Otra Persona", "87020254321"), (_order.CollectorFullName, _order.CollectorNationalId));
        VerifyCommitted();
    }

    [TestMethod]
    public async Task AKnownCylinderDoesNotNeedItsTare()
    {
        var known = Cylinder.Register("LLENO-1", 10, 12.5m);
        var command = Command with { DeliveredCylinders = [new() { SerialNumber = "LLENO-1", GrossWeightKilograms = 22.5m }] };
        Assert.AreEqual(ComgasErrors.CylinderTareRequired, await Fails(command));
        GetMock<ICylinderRepository>().Setup(cylinders => cylinders.FindBySerialNumber("LLENO-1", CancellationToken)).ReturnsAsync(known);

        await Sut.Handle(command, CancellationToken);

        Assert.AreEqual(_order.ContractId, known.ContractId);
        GetMock<ICylinderRepository>().Verify(cylinders => cylinders.Insert(It.IsAny<Cylinder>()), Times.Never);
    }

    [TestMethod]
    public async Task ItNeedsTheRightCodeTheLatestVersionAndAReadyOrder()
    {
        Assert.AreEqual(ComgasErrors.PickupCodeMismatch, await Fails(Command with { VerificationCode = "XXXXXX" }));
        Assert.AreEqual(ComgasErrors.PickupCodeMismatch, await Fails(Command with { ReservationCode = "nada" }));
        Assert.AreEqual(ComgasErrors.PickupCodeMismatch, await Fails(Command with { ReservationCode = ReservationCode.Generate().Value }));
        await Assert.ThrowsExceptionAsync<ConcurrentUpdateException>(() => Sut.Handle(Command with { RowVersion = 99 }, CancellationToken));
        OrderEmailSamples.Set(_order, nameof(Order.Status), OrderStatus.InWarehouse);
        Assert.AreEqual(ComgasErrors.PickupNotYetAvailable, await Fails(Command));
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
        VerifyCommitted(Times.Never());
    }

    private async Task<ComgasErrorType> Fails(RegisterOrderDeliveryCommand command) =>
        (await Assert.ThrowsExceptionAsync<ConflictException>(() => Sut.Handle(command, CancellationToken))).ErrorType;
}

[TestClass]
public sealed class TestReplaceDeliveredCylinderCommandHandler : CommandHandlerTesterBase<ReplaceDeliveredCylinderCommandHandler>
{
    private readonly Order _order = OrderEmailSamples.Order();
    private readonly Cylinder _faulty = Cylinder.Register("MALO", 10, 12.5m);

    public TestReplaceDeliveredCylinderCommandHandler()
    {
        OrderEmailSamples.Set(_order, nameof(Order.Status), OrderStatus.ReadyForPickup);
        _order.Deliver([(_faulty, 22.5m)], [], Now);
        GetMock<IOrderRepository>().Setup(orders => orders.FindByReservationCode(_order.ReservationCode, CancellationToken)).ReturnsAsync(_order);
        GetMock<IContractRepository>().Setup(contracts => contracts.GetById(_order.ContractId, CancellationToken)).ReturnsAsync(ContractSamples.Family());
        GetMock<ICylinderRepository>().Setup(cylinders => cylinders.FindBySerialNumber(It.IsAny<string>(), CancellationToken)).ReturnsAsync((Cylinder?)null);
        GetMock<ICylinderRepository>().Setup(cylinders => cylinders.FindBySerialNumber("MALO", CancellationToken)).ReturnsAsync(_faulty);
        GetMock<ICylinderRepository>().Setup(cylinders => cylinders.GetHeldBy(_order.ContractId, CancellationToken)).ReturnsAsync([_faulty]);
        GetMock<ICatalogReadRepository>();
        GetMock<IUserRepository>().Setup(users => users.GetNames(It.IsAny<IReadOnlyCollection<Guid>>(), CancellationToken)).ReturnsAsync(new Dictionary<Guid, string>());
    }

    private ReplaceDeliveredCylinderCommand Command => new()
    {
        ReservationCode = _order.ReservationCode.Value,
        ReturnedSerialNumber = " malo ",
        DeliveredCylinder = new() { SerialNumber = "bueno", GrossWeightKilograms = 22.5m, TareWeightKilograms = 12.5m },
        Reason = "Fuga",
        RowVersion = _order.RowVersion,
    };

    [TestMethod]
    public async Task TheFaultyCylinderComesBackAndTheNewOneIsRegistered()
    {
        var detail = await Sut.Handle(Command, CancellationToken);

        Assert.IsNull(_faulty.ContractId);
        Assert.AreEqual("CylinderReplaced", detail.Timeline[^1].Type);
        Assert.AreEqual(0, detail.ReplaceableCylinders.Count, "El que tenía ya no se puede cambiar.");
        GetMock<ICylinderRepository>().Verify(cylinders => cylinders.Insert(It.Is<Cylinder>(cylinder => cylinder.SerialNumber == "BUENO" && cylinder.ContractId == _order.ContractId)), Times.Once);
        VerifyCommitted();
    }

    [TestMethod]
    public async Task ItNeedsAnExistingOrderAndCylinderAndTheLatestVersion()
    {
        await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.Handle(Command with { ReservationCode = "nada" }, CancellationToken));
        await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.Handle(Command with { ReservationCode = ReservationCode.Generate().Value }, CancellationToken));
        await Assert.ThrowsExceptionAsync<ConcurrentUpdateException>(() => Sut.Handle(Command with { RowVersion = 99 }, CancellationToken));
        var unknown = await Assert.ThrowsExceptionAsync<ConflictException>(() => Sut.Handle(Command with { ReturnedSerialNumber = "OTRO" }, CancellationToken));
        Assert.AreEqual(ComgasErrors.CylinderNotInOrder, unknown.ErrorType);
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
        VerifyCommitted(Times.Never());
    }
}

[TestClass]
public sealed class TestVerifyPickupCodeQueryHandler : ComgasTesterBase<VerifyPickupCodeQueryHandler>
{
    [TestMethod]
    public async Task TheQrOrTheTypedCodesOpenTheOrderWithTheCylindersOfItsContract()
    {
        var order = OrderEmailSamples.Order(refills: 1);
        var code = PickupCode.Generate(order.ReservationCode);
        OrderEmailSamples.Set(order, nameof(Order.Status), OrderStatus.Paid);
        order.ChangeStatus(OrderStatus.InWarehouse, null, Now);
        OrderEmailSamples.Set(order, nameof(Order.ProtectedPickupCode), "cifrado");
        GetMock<ISecretProtector>().Setup(protector => protector.Unprotect("cifrado")).Returns(code.ToString());
        GetMock<IOrderRepository>().Setup(orders => orders.FindByReservationCode(order.ReservationCode, CancellationToken)).ReturnsAsync(order);
        GetMock<IContractRepository>().Setup(contracts => contracts.GetById(order.ContractId, CancellationToken)).ReturnsAsync(ContractSamples.Family());
        GetMock<ICylinderRepository>().Setup(cylinders => cylinders.GetHeldBy(order.ContractId, CancellationToken)).ReturnsAsync([Cylinder.Register("VACIO-1", 10, 12.5m)]);
        GetMock<ICatalogReadRepository>();
        GetMock<IUserRepository>().Setup(users => users.GetNames(It.IsAny<IReadOnlyCollection<Guid>>(), CancellationToken)).ReturnsAsync(new Dictionary<Guid, string>());

        var scanned = await Sut.Handle(new VerifyPickupCodeQuery(code.Content, null, null), CancellationToken);
        var typed = await Sut.Handle(new VerifyPickupCodeQuery(null, order.ReservationCode.Value, code.VerificationCode), CancellationToken);

        Assert.AreEqual((order.ReservationCode.Value, 1, "VACIO-1"), (scanned.Order.ReservationCode, scanned.CylindersToDeliverQuantity, scanned.HeldCylinders.Single()));
        Assert.AreEqual(scanned.Order.ReservationCode, typed.Order.ReservationCode);
        await Assert.ThrowsExceptionAsync<ConflictException>(() => Sut.Handle(new VerifyPickupCodeQuery("otra cosa", null, null), CancellationToken));

        // Listo antes de tiempo: se dice al comprobar el código, sin esperar a que se pesen los cilindros.
        order.ChangeStatus(OrderStatus.ReadyForPickup, null, Now);
        OrderEmailSamples.Set(order, nameof(Order.PaidAt), Now.AddHours(-23));
        var early = await Assert.ThrowsExceptionAsync<ConflictException>(() => Sut.Handle(new VerifyPickupCodeQuery(code.Content, null, null), CancellationToken));
        Assert.AreEqual(ComgasErrors.PickupNotYetAvailable, early.ErrorType);
        OrderEmailSamples.Set(order, nameof(Order.PaidAt), Now.AddHours(-24));
        Assert.AreEqual(OrderStatus.ReadyForPickup, (await Sut.Handle(new VerifyPickupCodeQuery(code.Content, null, null), CancellationToken)).Order.Status);
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }
}

[TestClass]
public sealed class TestQueueDeliveredEmailWhenDeliveredOrderDomainEventHandler : ComgasTesterBase<QueueDeliveredEmailWhenDeliveredOrderDomainEventHandler>
{
    [TestMethod]
    public async Task ThePayerAndTheHolderReceiveTheCylindersAndTheirWeight()
    {
        var queued = new List<OutboxEmail>();
        var order = OrderEmailSamples.Order();
        OrderEmailSamples.Set(order, nameof(Order.Status), OrderStatus.ReadyForPickup);
        order.Deliver([(Cylinder.Register("LLENO-1", 10, 12.5m), 22.55m)], [], Now);
        GetMock<IUserRepository>();
        GetMock<ISecretProtector>();
        GetMock<IOutboxEmailRepository>().Setup(repository => repository.Insert(It.IsAny<OutboxEmail>())).Callback<OutboxEmail>(queued.Add);
        GetMock<IOrderRepository>().Setup(orders => orders.GetById(order.Id, CancellationToken)).ReturnsAsync(order);
        GetMock<ICatalogReadRepository>().Setup(catalog => catalog.FindPickupPoint(order.PickupPointId, CancellationToken)).ReturnsAsync(OrderEmailSamples.Point());

        await Sut.Handle(new DeliveredOrderDomainEvent(order.Id, Now), CancellationToken);

        Assert.AreEqual(2, queued.Count);
        Assert.AreEqual(EmailTemplateCode.OrderDelivered, queued[0].TemplateCode);
        var data = JsonSerializer.Deserialize<Dictionary<string, string>>(queued[0].TemplateData)!;
        Assert.AreEqual(("LLENO-1 (10,05 kg)", "14 de diciembre, 10:30"), (data["cylinders"], data["deliveredOn"]));
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }
}
