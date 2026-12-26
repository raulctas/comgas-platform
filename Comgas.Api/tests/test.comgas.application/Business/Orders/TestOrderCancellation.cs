using System.Text.Json;
using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Orders.Events;
using Comgas.Application.Business.Orders.Management;
using Comgas.Application.Business.Payments;
using Comgas.Application.Business.Security;
using Comgas.Application.Tests.Business.Contracts;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;
using Comgas.Domain.Emails;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;
using Comgas.Domain.Users;
using Moq;

namespace Comgas.Application.Tests.Business.Orders;

[TestClass]
public sealed class TestCancelOrderCommandHandler : CommandHandlerTesterBase<CancelOrderCommandHandler>
{
    [TestMethod]
    public async Task TheOrderIsCancelledIfNobodyChangedItBefore()
    {
        var order = OrderEmailSamples.Order();
        GetMock<IOrderRepository>().Setup(orders => orders.FindByReservationCode(order.ReservationCode, CancellationToken)).ReturnsAsync(order);
        GetMock<IContractRepository>().Setup(contracts => contracts.GetById(order.ContractId, CancellationToken)).ReturnsAsync(ContractSamples.Family());
        GetMock<ICatalogReadRepository>();
        GetMock<ICylinderRepository>();
        GetMock<IPaymentGateway>();
        GetMock<IPaymentRepository>().Setup(payments => payments.GetCharges(order.Id, CancellationToken)).ReturnsAsync([]);
        GetMock<IUserRepository>().Setup(users => users.GetNames(It.IsAny<IReadOnlyCollection<Guid>>(), CancellationToken)).ReturnsAsync(new Dictionary<Guid, string>());
        var command = new CancelOrderCommand { ReservationCode = order.ReservationCode.Value, Reason = "Se arrepintió", RowVersion = order.RowVersion };

        await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.Handle(command with { ReservationCode = "nada" }, CancellationToken));
        await Assert.ThrowsExceptionAsync<ConcurrentUpdateException>(() => Sut.Handle(command with { RowVersion = 99 }, CancellationToken));
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
        VerifyNotCommitted();
        var detail = await Sut.Handle(command, CancellationToken);

        Assert.AreEqual((OrderStatus.Cancelled, Now, false), (detail.Status, detail.CancelledAt, detail.CanBeCancelled));
        VerifyCommitted();
    }
}

[TestClass]
public sealed class TestRefundOrderCommandHandler : CommandHandlerTesterBase<RefundOrderCommandHandler>
{
    private readonly Order _order = OrderEmailSamples.Order();
    private readonly List<Payment> _refunds = [];
    private readonly Payment _first;
    private readonly Payment _duplicated;

    public TestRefundOrderCommandHandler()
    {
        _order.MarkAsPaid(Now, Now, "cifrado", "R-1");
        _order.Cancel("Se arrepintió", Now);
        (_first, _duplicated) = (Charge("R-1"), Charge("R-2"));
        GetMock<IOrderRepository>().Setup(orders => orders.FindByReservationCode(_order.ReservationCode, CancellationToken)).ReturnsAsync(_order);
        GetMock<IContractRepository>().Setup(contracts => contracts.GetById(_order.ContractId, CancellationToken)).ReturnsAsync(ContractSamples.Family());
        GetMock<ICatalogReadRepository>();
        GetMock<ICylinderRepository>();
        GetMock<IUserRepository>().Setup(users => users.GetNames(It.IsAny<IReadOnlyCollection<Guid>>(), CancellationToken)).ReturnsAsync(new Dictionary<Guid, string>());
        GetMock<IPaymentRepository>().Setup(payments => payments.GetCharges(_order.Id, CancellationToken)).ReturnsAsync([_duplicated, _first]);
        GetMock<IPaymentRepository>().Setup(payments => payments.Insert(It.IsAny<Payment>())).Callback<Payment>(_refunds.Add);
        GetMock<IPaymentGateway>().SetupGet(gateway => gateway.IsAvailable).Returns(true);
        GatewayAnswers("R-1", true);
        GatewayAnswers("R-2", true);
    }

    private RefundOrderCommand Command(decimal amount) =>
        new() { ReservationCode = _order.ReservationCode.Value, Amount = amount, Reason = "Se arrepintió", RowVersion = _order.RowVersion };

    [TestMethod]
    public async Task ItStartsWithTheLastChargeAndEndsWhenNothingIsLeft()
    {
        var partial = await Sut.Handle(Command(105), CancellationToken);
        Assert.AreEqual((OrderStatus.Cancelled, 105m, 105m), (partial.Status, partial.Refunded.Amount, partial.Refundable.Amount));
        Assert.AreEqual((_duplicated.Id, PaymentStatus.Succeeded), (_refunds.Single().RefundedPaymentId, _refunds.Single().Status));

        var rest = await Sut.Handle(Command(105), CancellationToken);
        Assert.AreEqual((OrderStatus.Refunded, 210m, 0m), (rest.Status, rest.Refunded.Amount, rest.Refundable.Amount));
        Assert.AreEqual(_first.Id, _refunds[^1].RefundedPaymentId);
        Assert.AreEqual(ComgasErrors.RefundExceedsPaidAmount, await Error(1));
    }

    [TestMethod]
    public async Task WhatTheGatewayDoesNotRefundCanBeTriedAgain()
    {
        GatewayAnswers("R-1", false);
        Assert.AreEqual(ComgasErrors.PaymentGatewayError, await Error(210));
        Assert.AreEqual((OrderStatus.Cancelled, 0m, 105m), (_order.Status, _duplicated.RefundableAmount, _first.RefundableAmount));
        CollectionAssert.AreEqual(new[] { PaymentStatus.Succeeded, PaymentStatus.Failed }, _refunds.Select(refund => refund.Status).ToArray());
        StringAssert.StartsWith(_order.Events[^1].Note, "105.00 USD.");

        var events = _order.Events.Count;
        Assert.AreEqual(ComgasErrors.PaymentGatewayError, await Error(105));
        Assert.AreEqual(events, _order.Events.Count, "Si no se devuelve nada, el pedido no cambia.");
        GatewayAnswers("R-1", true);
        Assert.AreEqual(OrderStatus.Refunded, (await Sut.Handle(Command(105), CancellationToken)).Status);
    }

    [TestMethod]
    public async Task WithoutAGatewayNothingIsRefunded()
    {
        GetMock<IPaymentGateway>().SetupGet(gateway => gateway.IsAvailable).Returns(false);
        Assert.AreEqual(ComgasErrors.PaymentNotAvailable, await Error(1));
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
        VerifyNotCommitted();
    }

    [TestMethod]
    public async Task WithoutAGatewayOnlyTheTestOrdersAreRefundedWhileThereIsATestAccount()
    {
        GetMock<IPaymentGateway>().SetupGet(gateway => gateway.IsAvailable).Returns(false);
        _order.MarkAsTest();
        Assert.AreEqual(ComgasErrors.PaymentNotAvailable, await Error(210));

        GetMock<IPaymentGateway>().SetupGet(gateway => gateway.TestAccountEmail).Returns("prueba@example.com");
        Assert.AreEqual(OrderStatus.Refunded, (await Sut.Handle(Command(210), CancellationToken)).Status);
    }

    private async Task<ComgasErrorType> Error(decimal amount) =>
        (await Assert.ThrowsExceptionAsync<ConflictException>(() => Sut.Handle(Command(amount), CancellationToken))).ErrorType;

    private Payment Charge(string reference)
    {
        var charge = Payment.Start(_order.Id, _order.Total, PaymentProvider.Fake);
        charge.Complete(true, reference, _order.Total, "{}", Now);
        return charge;
    }

    private void GatewayAnswers(string reference, bool succeeded) =>
        GetMock<IPaymentGateway>().Setup(gateway => gateway.Refund(It.IsAny<Payment>(), reference, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Payment refund, string _, CancellationToken _) => new RefundResult(succeeded, $"D-{refund.Id}", "{}"));
}

[TestClass]
public sealed class TestQueueCancelledEmailWhenCancelledOrderDomainEventHandler : ComgasTesterBase<QueueCancelledEmailWhenCancelledOrderDomainEventHandler>
{
    [TestMethod]
    [DataRow(true, true, 2, "", "105.00")]
    [DataRow(true, false, 2, "", "")]
    [DataRow(false, false, 1, "1", "")]
    public async Task TheHolderIsAlsoToldIfItWasPaid(bool wasPaid, bool hasCharge, int recipients, string notCharged, string refundAmount)
    {
        var order = OrderEmailSamples.Order();
        var charge = Payment.Start(order.Id, order.Total, PaymentProvider.Fake);
        charge.Complete(true, "R-1", order.Total, "{}", Now);
        GetMock<IPaymentRepository>().Setup(payments => payments.GetCharges(order.Id, CancellationToken)).ReturnsAsync(hasCharge ? [charge] : []);
        var queued = CaptureEmails(order);

        await Sut.Handle(new CancelledOrderDomainEvent(order.Id, wasPaid, Now), CancellationToken);

        Assert.AreEqual(recipients, queued.Count);
        var data = JsonSerializer.Deserialize<Dictionary<string, string>>(queued[0].TemplateData)!;
        Assert.AreEqual((EmailTemplateCode.OrderCancelled, notCharged, refundAmount), (queued[0].TemplateCode, data["notCharged"], data["refundAmount"]));
        Assert.IsFalse(data.ContainsKey("reason"), "El motivo es interno.");
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }

    private List<OutboxEmail> CaptureEmails(Order order)
    {
        var queued = new List<OutboxEmail>();
        GetMock<IUserRepository>();
        GetMock<ISecretProtector>();
        GetMock<IOutboxEmailRepository>().Setup(repository => repository.Insert(It.IsAny<OutboxEmail>())).Callback<OutboxEmail>(queued.Add);
        GetMock<IOrderRepository>().Setup(orders => orders.GetById(order.Id, CancellationToken)).ReturnsAsync(order);
        GetMock<ICatalogReadRepository>().Setup(catalog => catalog.FindPickupPoint(order.PickupPointId, CancellationToken)).ReturnsAsync(OrderEmailSamples.Point());
        return queued;
    }
}

[TestClass]
public sealed class TestQueueRefundedEmailWhenRefundedOrderDomainEventHandler : ComgasTesterBase<QueueRefundedEmailWhenRefundedOrderDomainEventHandler>
{
    [TestMethod]
    public async Task OnlyThePayerIsToldHowMuch()
    {
        var order = OrderEmailSamples.Order();
        var queued = new List<OutboxEmail>();
        GetMock<IUserRepository>();
        GetMock<ISecretProtector>();
        GetMock<IOutboxEmailRepository>().Setup(repository => repository.Insert(It.IsAny<OutboxEmail>())).Callback<OutboxEmail>(queued.Add);
        GetMock<IOrderRepository>().Setup(orders => orders.GetById(order.Id, CancellationToken)).ReturnsAsync(order);
        GetMock<ICatalogReadRepository>().Setup(catalog => catalog.FindPickupPoint(order.PickupPointId, CancellationToken)).ReturnsAsync(OrderEmailSamples.Point());

        await Sut.Handle(new RefundedOrderDomainEvent(order.Id, 39.5m, Now), CancellationToken);

        Assert.AreEqual((order.Payer.Email, EmailTemplateCode.OrderRefunded), (queued.Single().RecipientEmail, queued.Single().TemplateCode));
        Assert.AreEqual("39.50", JsonSerializer.Deserialize<Dictionary<string, string>>(queued.Single().TemplateData)!["refundAmount"]);
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }
}
