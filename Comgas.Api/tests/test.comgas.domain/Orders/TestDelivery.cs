using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain.Common;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;
using Comgas.Domain.Locations;
using Comgas.Domain.Orders;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;

namespace Comgas.Domain.Tests.Orders;

[TestClass]
public sealed class TestDelivery
{
    private static readonly DateTime At = new(2027, 1, 12, 15, 0, 0, DateTimeKind.Utc);
    private readonly Order _order = RefillOrder();
    private readonly Cylinder _empty = Cylinder.Register("VACIO-1", 10, 12.5m);

    public TestDelivery() => _empty.AssignTo(_order.ContractId, null);

    [TestMethod]
    public void TheFullCylinderGoesToTheContractAndTheEmptyOneComesBack()
    {
        var full = Full("lleno 1");

        _order.Deliver([(full, 22.4m)], [_empty], At);

        Assert.AreEqual((OrderStatus.Delivered, At), (_order.Status, _order.DeliveredAt));
        Assert.AreEqual((_order.ContractId, _order.Id), (full.ContractId, full.LastOrderId));
        Assert.IsNull(_empty.ContractId);
        var (delivered, returned) = (_order.DeliveryCylinders[0], _order.DeliveryCylinders[1]);
        Assert.AreEqual((_order.Id, full.Id, "LLENO1", DeliveryCylinderDirection.Delivered, 22.4m, 9.9m), (delivered.OrderId, delivered.CylinderId, delivered.SerialNumber, delivered.Direction, delivered.GrossWeightKilograms, delivered.NetWeightKilograms));
        Assert.AreEqual((DeliveryCylinderDirection.Returned, null, null), (returned.Direction, returned.GrossWeightKilograms, returned.NetWeightKilograms));
        Assert.AreEqual("Lo recogió Pedro Autorizado. Cilindros entregados: LLENO1. Vacíos recibidos: VACIO-1.", _order.Events[^1].Note);
        Assert.AreEqual(_order.Id, _order.DomainEvents.OfType<DeliveredOrderDomainEvent>().Single().OrderId);
        Assert.AreEqual(ComgasErrors.OrderAlreadyDelivered, Error(() => _order.Deliver([], [], At)));
    }

    [TestMethod]
    [DataRow(null, "Luis Mensajero", "88020254321", "Lo recogió Luis Mensajero, mensajero de Pedro Autorizado.")]
    [DataRow("88020254321", "Luis Mensajero", "88020254321", "Lo recogió Luis Mensajero, mensajero de Pedro Autorizado.")]
    [DataRow("90020223456", "Pedro Autorizado", "90020223456", "Lo recogió Pedro Autorizado.")]
    public void WithAMessengerOnlyTheyOrTheFinalCustomerCollectIt(string? cameWith, string name, string nationalId, string note)
    {
        var order = Place(ProductType.InstallationModule, 1, new PickupPerson(null, "Luis Mensajero", "88020254321", "+5358888888"));
        Assert.AreEqual(ComgasErrors.CollectorNotAuthorized, Error(() => order.Deliver([], [], At, new OrderCollector("Otra Persona", new NationalId("87020254321")))));

        order.Deliver([], [], At, cameWith is null ? null : new OrderCollector("Como lo escriban", new NationalId(cameWith)));

        Assert.AreEqual((name, nationalId, name), (order.CollectorFullName, order.CollectorNationalId, order.CollectedByName));
        Assert.AreEqual(note, order.Events[^1].Note);
    }

    [TestMethod]
    public void WithoutAMessengerSomeoneElseCanCollectItAndIsWrittenDown()
    {
        var order = Place(ProductType.InstallationModule, 1);

        order.Deliver([], [], At, new OrderCollector("Otra Persona", new NationalId("87020254321")));

        Assert.AreEqual(("Otra Persona", "87020254321"), (order.CollectorFullName, order.CollectorNationalId));
        Assert.AreEqual("Lo recogió Otra Persona (carné 87020254321, sin figurar en el pedido), con el carné de Pedro Autorizado.", order.Events[^1].Note);
    }

    [TestMethod]
    public void EverythingHasToMatchBeforeDelivering()
    {
        var taken = Full("AJENO");
        taken.AssignTo(Guid.CreateVersion7(), null);

        Assert.AreEqual(ComgasErrors.ReturnedCylinderMismatch, Error(() => _order.Deliver([(Full("A"), 22.5m)], [], At)));
        Assert.AreEqual(ComgasErrors.ReturnedCylinderMismatch, Error(() => _order.Deliver([(Full("A"), 22.5m)], [taken], At)));
        Assert.AreEqual(ComgasErrors.DeliveredCylinderMismatch, Error(() => _order.Deliver([], [_empty], At)));
        Assert.AreEqual(ComgasErrors.CylinderHeldByAnotherContract, Error(() => _order.Deliver([(taken, 22.5m)], [_empty], At)));
        Assert.AreEqual(ComgasErrors.CylinderUnderweight, Error(() => _order.Deliver([(Full("A"), 22.39m)], [_empty], At)));
        Assert.AreEqual(OrderStatus.ReadyForPickup, _order.Status);

        typeof(Order).GetProperty(nameof(Order.Status))!.SetValue(_order, OrderStatus.InWarehouse);
        Assert.AreEqual(ComgasErrors.PickupNotYetAvailable, Error(() => _order.Deliver([(Full("A"), 22.5m)], [_empty], At)));
        Assert.ThrowsException<ArgumentNullException>(() => _order.Deliver(null!, [], At));
        Assert.ThrowsException<ArgumentNullException>(() => _order.Deliver([], null!, At));
        Assert.ThrowsException<ArgumentNullException>(() => Cylinder.NormalizeSerialNumber(null!));
    }

    [TestMethod]
    public void AReadyOrderIsNotDeliveredUntil24HoursAfterThePayment()
    {
        typeof(Order).GetProperty(nameof(Order.PaidAt))!.SetValue(_order, At.AddHours(-24));

        Assert.AreEqual(ComgasErrors.PickupNotYetAvailable, Error(() => _order.Deliver([(Full("A"), 22.5m)], [_empty], At.AddSeconds(-1))));
        _order.Deliver([(Full("A"), 22.5m)], [_empty], At);

        Assert.AreEqual(OrderStatus.Delivered, _order.Status);
    }

    [TestMethod]
    public void ATestOrderIsDeliveredWithoutWaitingOnceItIsReady()
    {
        typeof(Order).GetProperty(nameof(Order.PaidAt))!.SetValue(_order, At);
        _order.MarkAsTest();

        typeof(Order).GetProperty(nameof(Order.Status))!.SetValue(_order, OrderStatus.InWarehouse);
        Assert.AreEqual(ComgasErrors.PickupNotYetAvailable, Error(() => _order.Deliver([(Full("A"), 22.5m)], [_empty], At)));

        typeof(Order).GetProperty(nameof(Order.Status))!.SetValue(_order, OrderStatus.ReadyForPickup);
        _order.Deliver([(Full("A"), 22.5m)], [_empty], At);
        Assert.AreEqual(OrderStatus.Delivered, _order.Status);
    }

    [TestMethod]
    public void TheLongestDeliveryFitsInTheHistoryAndAModuleMovesNoCylinder()
    {
        var many = Place(ProductType.Refill, 10);
        var empties = Enumerable.Range(0, 10).Select(index => Full($"VACIO-CON-UN-NUMERO-LARGO-{index:0000}")).ToList();
        empties.ForEach(cylinder => cylinder.AssignTo(many.ContractId, null));
        many.Deliver([.. Enumerable.Range(0, 10).Select(index => (Full($"LLENO-CON-UN-NUMERO-LARGO-{index:0000}"), 22.5m))], empties, At);
        StringAssert.StartsWith(many.Events[^1].Note, "Lo recogió Pedro Autorizado.");
        Assert.IsTrue(many.Events[^1].Note!.Length < OrderEvent.NoteMaxLength - 200, "Queda sitio para un nombre largo.");

        var module = Place(ProductType.InstallationModule, 1);
        module.Deliver([], [], At);
        Assert.AreEqual("Lo recogió Pedro Autorizado.", module.Events[^1].Note);
    }

    [TestMethod]
    public void AFaultyCylinderIsReplacedOnlyWhileTheContractHoldsIt()
    {
        var (faulty, good) = (Full("MALO"), Full("BUENO"));
        Assert.AreEqual(ComgasErrors.CylinderNotInOrder, Error(() => _order.ReplaceCylinder(_empty, good, 22.5m, "Fuga")));
        _order.Deliver([(faulty, 22.5m)], [_empty], At);
        Assert.AreEqual(ComgasErrors.NoteRequired, Assert.ThrowsException<ComgasException>(() => _order.ReplaceCylinder(faulty, good, 22.5m, " ")).ErrorType);
        Assert.AreEqual(ComgasErrors.CylinderHeldByAnotherContract, Error(() => _order.ReplaceCylinder(faulty, faulty, 22.5m, "Fuga")));
        Assert.AreEqual(ComgasErrors.CylinderUnderweight, Error(() => _order.ReplaceCylinder(faulty, good, 20m, "Fuga")));
        Assert.AreEqual(faulty, _order.GetReplaceable([faulty, good, _empty]).Single());

        _order.ReplaceCylinder(faulty, good, 22.5m, " Fuga en la válvula ");

        Assert.IsNull(faulty.ContractId);
        Assert.AreEqual((_order.ContractId, _order.Id), (good.ContractId, good.LastOrderId));
        Assert.AreEqual(good, _order.GetReplaceable([faulty, good]).Single());
        CollectionAssert.AreEqual(new[] { DeliveryCylinderDirection.ReplacementDelivered, DeliveryCylinderDirection.ReplacementReturned }, _order.DeliveryCylinders.Skip(2).Select(item => item.Direction).ToArray());
        var replaced = _order.Events[^1];
        Assert.AreEqual((OrderEventType.CylinderReplaced, "MALO por BUENO. Fuga en la válvula", false), (replaced.Type, replaced.Note, replaced.IsVisibleToPayer));
        Assert.AreEqual(OrderStatus.Delivered, _order.Status);

        // Reparado, vuelve a servir de recambio; devuelto en otra recarga, ya no se puede cambiar.
        _order.ReplaceCylinder(good, faulty, 22.5m, "Otra fuga");
        Assert.AreEqual(faulty, _order.GetReplaceable([faulty, good]).Single());
        faulty.ReturnFrom(_order.ContractId);
        Assert.AreEqual(ComgasErrors.CylinderNotInOrder, Error(() => _order.ReplaceCylinder(faulty, good, 22.5m, "Fuga")));
        Assert.ThrowsException<ArgumentNullException>(() => _order.ReplaceCylinder(null!, good, 22.5m, "Fuga"));
        Assert.ThrowsException<ArgumentNullException>(() => _order.ReplaceCylinder(faulty, null!, 22.5m, "Fuga"));
    }

    [TestMethod]
    public void ACodeIsAcceptedOnlyForItsOrderFromTheQrOrTyped()
    {
        var reservationCode = ReservationCode.Generate();
        var code = PickupCode.Generate(reservationCode);

        Assert.AreEqual(reservationCode.Value, PickupCode.ReadReservationCode($" {code.Content} "));
        Assert.IsNull(PickupCode.ReadReservationCode(null));
        Assert.IsNull(PickupCode.ReadReservationCode("https://example.com/x.y"));
        Assert.IsTrue(code.Matches($" {code.Content} ", null));
        Assert.IsTrue(code.Matches(" ", $" {code.VerificationCode.ToLowerInvariant()} "));
        Assert.IsFalse(code.Matches(null, null));
        Assert.IsFalse(code.Matches(PickupCode.Generate(reservationCode).Content, code.VerificationCode));
    }

    private static Cylinder Full(string serialNumber) => Cylinder.Register(serialNumber, 10, 12.5m);

    private static ComgasErrorType Error(Action action) => Assert.ThrowsException<ConflictException>(action).ErrorType;

    private static Order RefillOrder() => Place(ProductType.Refill, 1);

    private static Order Place(ProductType type, int quantity, PickupPerson? messenger = null)
    {
        var product = Product.Create("producto", new("Producto", "Producto", string.Empty, string.Empty), type, type == ProductType.InstallationModule ? null : 10, Money.Dollars(39), 1);
        var municipality = new Municipality(Guid.CreateVersion7(), Guid.CreateVersion7(), "Cruces");
        municipality.Activate();
        var point = PickupPoint.Create("CFG-CRU", municipality, new PickupPointData("COMGAS Cruces", "Calle 1", null, null, [new OpeningHours(WeekDay.Tuesday, new TimeOnly(8, 0), new TimeOnly(16, 0))], [product.Id], 1, true));
        var details = new ContractDetails("María Pérez García", new NationalId("85010112345"), new PhoneNumber("+5351234567"), "maria@example.com", municipality.Id, "Calle 1", "es");
        var contract = Contract.Create(ContractNumber.Create(2027, 1), details, true, "v", At, Guid.CreateVersion7());
        var (order, _) = Order.Place(ReservationCode.Generate(), contract, point, new PickupPerson(null, "Pedro Autorizado", "90020223456", "+5359999999"), [(product, quantity)], type == ProductType.Refill ? quantity : 0, new PayerDetails("Ana", "ana@example.com", null, "ES"), "es", "v", Guid.CreateVersion7(), null, messenger);
        typeof(Order).GetProperty(nameof(Order.Status))!.SetValue(order, OrderStatus.ReadyForPickup);
        return order;
    }
}
