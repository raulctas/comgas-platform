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
public sealed class TestOrder
{
    private static readonly Product Cylinder = Product.Create("cilindro-nuevo-10kg", new("Cilindro", "Cilindro", string.Empty, string.Empty), ProductType.NewCylinderWithGas, 10, Money.Dollars(105), 1);
    private static readonly Product Refill = Product.Create("recarga-10kg", new("Recarga", "Recarga", string.Empty, string.Empty), ProductType.Refill, 10, Money.Dollars(39), 2);
    private static readonly Product Module = Product.Create("modulo-instalacion", new("Módulo", "Módulo", string.Empty, string.Empty), ProductType.InstallationModule, null, Money.Dollars(20), 3);
    private static readonly PickupPerson Collector = new(Guid.CreateVersion7(), "Pedro Gómez", "90010154321", "+5359999999");
    private static readonly PayerDetails Payer = new(" Ana Payer ", "ana@example.com", " ", "es");

    [TestMethod]
    public void PlaceCreatesAPlacedOrderWithPricesAndAToken()
    {
        var contract = Contract();
        var point = Point(Cylinder, Refill, Module);
        var key = Guid.CreateVersion7();

        var (order, token) = Order.Place(ReservationCode.Generate(), contract, point, Collector, [(Cylinder, 1), (Refill, 1), (Module, 1)], 1, Payer, "en", "2026-12", key, null);

        Assert.AreEqual(OrderStatus.Placed, order.Status);
        Assert.AreEqual(Money.Dollars(164), order.Total);
        Assert.AreEqual(order.Total, order.Subtotal);
        Assert.AreEqual(1, order.ExpectedReturnedCylindersQuantity);
        Assert.AreEqual(3, order.Lines.Count);
        Assert.AreEqual(39m, order.Lines[1].LineTotalAmount);
        Assert.AreEqual("María Pérez García", order.Holder.FullName);
        Assert.AreEqual("ES", order.Payer.CountryId);
        Assert.IsNull(order.Payer.Phone);
        Assert.AreEqual("a***@example.com", order.Payer.EmailMasked);
        Assert.AreEqual(point.Id, contract.PreferredPickupPointId);
        Assert.AreEqual(Collector.ContactId, contract.PreferredContactId);
        Assert.AreEqual(Collector, order.Pickup);
        Assert.IsTrue(order.AcceptsAccessToken(token.Value));
        Assert.IsFalse(order.AcceptsAccessToken("otro"));
        Assert.IsFalse(order.AcceptsAccessToken(null));
        Assert.AreEqual(64, order.AccessTokenHash.Length);
        Assert.AreEqual(OrderStatus.Placed, order.Events.Single().StatusTo);
        Assert.AreEqual(key, order.IdempotencyKey);
        Assert.AreEqual("en", order.LanguageCode);
    }

    [TestMethod]
    public void AMessengerCollectsOnBehalfOfTheFinalCustomer()
    {
        var messenger = new PickupPerson(Guid.CreateVersion7(), "Luis Mensajero", "88020254321", "+5358888888");
        var contract = Contract();

        var (own, _) = Order.Place(ReservationCode.Generate(), contract, Point(Cylinder), Collector, [(Cylinder, 1)], 0, Payer, "es", "v", Guid.CreateVersion7(), null);
        var (sent, _) = Order.Place(ReservationCode.Generate(), contract, Point(Cylinder), Collector, [(Cylinder, 1)], 0, Payer, "es", "v", Guid.CreateVersion7(), null, messenger);

        Assert.IsNull(own.Messenger);
        Assert.AreEqual((Collector, Collector.FullName), (own.ExpectedCollector, own.CollectedByName));
        Assert.AreEqual((Collector, messenger, messenger), (sent.Pickup, sent.Messenger, sent.ExpectedCollector));
        Assert.AreEqual(Collector.ContactId, contract.PreferredContactId, "Se propone al cliente final, no al mensajero.");
    }

    [TestMethod]
    public void PlaceEnforcesThePurchaseRules()
    {
        var contract = Contract();
        var point = Point(Cylinder, Refill);

        Assert.AreEqual(ComgasErrors.OrderWithoutLines, Error(() => Order.Place(ReservationCode.Generate(), contract, point, Collector, [], 0, Payer, "es", "v", Guid.CreateVersion7(), null)));
        Assert.AreEqual(ComgasErrors.CylinderLimitExceeded, Error(() => Order.Place(ReservationCode.Generate(), contract, point, Collector, [(Cylinder, 3)], 0, Payer, "es", "v", Guid.CreateVersion7(), null)));
        Assert.AreEqual(ComgasErrors.RefillExceedsHeldCylinders, Error(() => Order.Place(ReservationCode.Generate(), contract, point, Collector, [(Refill, 1)], 0, Payer, "es", "v", Guid.CreateVersion7(), null)));
        Assert.AreEqual(ComgasErrors.ProductNotAvailableAtPickupPoint, Error(() => Order.Place(ReservationCode.Generate(), contract, point, Collector, [(Module, 1)], 0, Payer, "es", "v", Guid.CreateVersion7(), null)));
        point.Deactivate();
        Assert.AreEqual(ComgasErrors.PickupPointNotActive, Error(() => Order.Place(ReservationCode.Generate(), contract, point, Collector, [(Cylinder, 1)], 0, Payer, "es", "v", Guid.CreateVersion7(), null)));
        contract.ChangeStatus(ContractStatus.Suspended);
        Assert.AreEqual(ComgasErrors.ContractNotActive, Error(() => Order.Place(ReservationCode.Generate(), contract, point, Collector, [(Cylinder, 1)], 0, Payer, "es", "v", Guid.CreateVersion7(), null)));
    }

    [TestMethod]
    public void PlaceRejectsLinesInDifferentCurrencies()
    {
        var euros = Product.Create("modulo-eur", new("Módulo", "Módulo", string.Empty, string.Empty), ProductType.InstallationModule, null, new Money(20, "EUR"), 4);

        Assert.AreEqual(ComgasErrors.OrderCurrencyMismatch, Error(() => Order.Place(ReservationCode.Generate(), Contract(), Point(Module, euros), Collector, [(Module, 1), (euros, 1)], 0, Payer, "es", "v", Guid.CreateVersion7(), null)));
    }

    [TestMethod]
    public void PayerKeepsTheirPhoneAndShortEmailsAreNotMasked()
    {
        var payer = new PayerDetails("Ana", " a@example.com ", " +34 600 000 000 ", " cu ");

        Assert.AreEqual("+34 600 000 000", payer.Phone);
        Assert.AreEqual("a@example.com", payer.EmailMasked);
        Assert.AreEqual("CU", payer.CountryId);
    }

    [TestMethod]
    public void HoldersAndPayersAreEqualWhenAllTheirDataAre()
    {
        var municipality = Guid.CreateVersion7();
        var holder = new HolderSnapshot("María", "85010112345", "+5351234567", "maria@example.com", municipality);

        Assert.AreEqual(holder, new HolderSnapshot("María", "85010112345", "+5351234567", "maria@example.com", municipality));
        Assert.AreNotEqual(holder, new HolderSnapshot("María", "85010112345", "+5351234567", "maria@example.com", Guid.CreateVersion7()));
        Assert.AreEqual(Payer, new PayerDetails("Ana Payer", "ana@example.com", null, "ES"));
        Assert.AreNotEqual(Payer, new PayerDetails("Ana Payer", "ana@example.com", null, "CU"));
    }

    [TestMethod]
    public void TheManagerMovesAPaidOrderToTheWarehouseAndToThePickupPoint()
    {
        var at = new DateTime(2027, 1, 10, 10, 0, 0, DateTimeKind.Utc);
        var order = InStatus(OrderStatus.Paid);

        order.ChangeStatus(OrderStatus.InWarehouse, " ", at);
        Assert.IsNull(order.PickupAvailableFrom);
        order.ChangeStatus(OrderStatus.ReadyForPickup, null, at);
        Assert.AreEqual(at, order.PickupAvailableFrom);
        order.ChangeStatus(OrderStatus.Incident, " Cilindro golpeado ", at.AddDays(1));
        order.ChangeStatus(OrderStatus.ReadyForPickup, "Cambiado", at.AddDays(2));

        Assert.AreEqual(OrderStatus.ReadyForPickup, order.Status);
        Assert.AreEqual(at.AddDays(2), order.PickupAvailableFrom, "Tras una incidencia se puede recoger desde que vuelve a estar listo.");
        CollectionAssert.AreEqual(new[] { null, null, "Cilindro golpeado", "Cambiado" }, order.Events.Skip(1).Select(item => item.Note).ToArray());
        CollectionAssert.AreEqual(
            new[] { OrderStatus.InWarehouse, OrderStatus.ReadyForPickup, OrderStatus.Incident, OrderStatus.ReadyForPickup },
            order.DomainEvents.Cast<ChangedOrderStatusDomainEvent>().Select(item => item.Status).ToArray(),
            "Cada cambio avisa al cliente.");
        Assert.AreEqual(OrderStatus.Incident, order.Events[^1].StatusFrom);
        Assert.AreEqual(OrderStatus.ReadyForPickup, order.Events[^1].StatusTo);
    }

    [TestMethod]
    [DataRow(OrderStatus.Placed, "")]
    [DataRow(OrderStatus.Paid, "InWarehouse,Incident")]
    [DataRow(OrderStatus.InWarehouse, "ReadyForPickup,Incident")]
    [DataRow(OrderStatus.ReadyForPickup, "Incident")]
    [DataRow(OrderStatus.Incident, "InWarehouse,ReadyForPickup")]
    [DataRow(OrderStatus.Delivered, "")]
    [DataRow(OrderStatus.Cancelled, "")]
    [DataRow(OrderStatus.Refunded, "")]
    public void OnlyTheAllowedStatusChangesAreAccepted(OrderStatus from, string allowed)
    {
        Assert.AreEqual(allowed, string.Join(',', InStatus(from).AllowedStatuses));
        foreach (var target in Enum.GetValues<OrderStatus>().Except(InStatus(from).AllowedStatuses))
        {
            Assert.AreEqual(ComgasErrors.OrderInvalidStatusTransition, Error(() => InStatus(from).ChangeStatus(target, "nota", DateTime.UtcNow)));
        }
    }

    [TestMethod]
    public void AnOrderIsPaidOnce()
    {
        var at = new DateTime(2027, 1, 10, 10, 0, 0, DateTimeKind.Utc);
        var order = InStatus(OrderStatus.Placed);

        Assert.IsFalse(order.HasPickupCode);
        order.MarkAsPaid(at, at.AddDays(1), "cifrado", "R-1");

        Assert.AreEqual((OrderStatus.Paid, at, at.AddDays(1)), (order.Status, order.PaidAt, order.PickupAvailableFrom));
        Assert.IsTrue(order.HasPickupCode);
        Assert.AreEqual(new PaidOrderDomainEvent(order.Id, "R-1", at), order.DomainEvents.OfType<PaidOrderDomainEvent>().Single());
        Assert.AreEqual((OrderStatus.Placed, OrderStatus.Paid, true), (order.Events[^1].StatusFrom, order.Events[^1].StatusTo, order.Events[^1].IsVisibleToPayer));
        Assert.AreEqual(ComgasErrors.OrderInvalidStatusTransition, Error(() => order.MarkAsPaid(at, at, "cifrado", "R-1")));
        Assert.IsFalse(order.ExpireUnpaid(at), "Ya no espera el pago.");
    }

    [TestMethod]
    [DataRow(OrderStatus.Placed, true)]
    [DataRow(OrderStatus.Paid, true)]
    [DataRow(OrderStatus.InWarehouse, true)]
    [DataRow(OrderStatus.ReadyForPickup, true)]
    [DataRow(OrderStatus.Incident, true)]
    [DataRow(OrderStatus.Delivered, false)]
    [DataRow(OrderStatus.Cancelled, false)]
    [DataRow(OrderStatus.Refunded, false)]
    public void TheTeamCancelsAnOrderUntilItIsDelivered(OrderStatus status, bool allowed)
    {
        var at = new DateTime(2027, 1, 10, 10, 0, 0, DateTimeKind.Utc);
        var order = InStatus(status);
        Assert.AreEqual(ComgasErrors.NoteRequired, Error(() => order.Cancel(" ", at)));
        Assert.AreEqual(allowed, order.CanBeCancelled);
        if (!allowed)
        {
            Assert.AreEqual(ComgasErrors.OrderInvalidStatusTransition, Error(() => order.Cancel("Se arrepintió", at)));
            return;
        }

        order.Cancel(" Se arrepintió ", at);

        Assert.AreEqual((OrderStatus.Cancelled, at), (order.Status, order.CancelledAt));
        Assert.AreEqual((status, OrderStatus.Cancelled, "Se arrepintió", true), (order.Events[^1].StatusFrom, order.Events[^1].StatusTo, order.Events[^1].Note, order.Events[^1].IsVisibleToPayer));
        Assert.AreEqual(order.PaidAt is not null, order.DomainEvents.OfType<CancelledOrderDomainEvent>().Single().WasPaid);
    }

    [TestMethod]
    public void AllTheMoneyIsRefundedOnlyIfNobodyCanCollectTheOrder()
    {
        var at = new DateTime(2027, 1, 10, 10, 0, 0, DateTimeKind.Utc);
        var order = InStatus(OrderStatus.Paid);
        Assert.AreEqual(ComgasErrors.RefundExceedsPaidAmount, Error(() => order.EnsureCanBeRefunded(0, 105)));
        Assert.AreEqual(ComgasErrors.RefundExceedsPaidAmount, Error(() => order.EnsureCanBeRefunded(106, 105)));
        Assert.AreEqual(ComgasErrors.RefundNeedsCancellation, Error(() => order.EnsureCanBeRefunded(105, 105)));
        order.EnsureCanBeRefunded(5, 105);
        InStatus(OrderStatus.Delivered).EnsureCanBeRefunded(105, 105);

        order.RegisterRefund(Money.Dollars(5), 100, " Descuento ", at);
        Assert.AreEqual((OrderStatus.Paid, OrderEventType.Refund, "5.00 USD. Descuento", false), (order.Status, order.Events[^1].Type, order.Events[^1].Note, order.Events[^1].IsVisibleToPayer));
        order.Cancel("Se arrepintió", at);
        order.RegisterRefund(Money.Dollars(40), 60, "Una parte", at);
        Assert.AreEqual(OrderStatus.Cancelled, order.Status);
        order.EnsureCanBeRefunded(60, 60);
        order.RegisterRefund(Money.Dollars(60), 0, "El resto", at);

        Assert.AreEqual((OrderStatus.Refunded, OrderStatus.Refunded, true), (order.Status, order.Events[^1].StatusTo, order.Events[^1].IsVisibleToPayer));
        CollectionAssert.AreEqual(new[] { 5m, 40m, 60m }, order.DomainEvents.OfType<RefundedOrderDomainEvent>().Select(item => item.Amount).ToArray());
        Assert.ThrowsException<ArgumentNullException>(() => order.RegisterRefund(null!, 0, "x", at));
    }

    [TestMethod]
    public void AnUnpaidOrderExpiresOnce()
    {
        var at = new DateTime(2027, 1, 10, 10, 0, 0, DateTimeKind.Utc);
        var order = InStatus(OrderStatus.Placed);

        Assert.IsTrue(order.ExpireUnpaid(at));
        Assert.IsFalse(order.ExpireUnpaid(at));

        Assert.AreEqual((OrderStatus.Cancelled, at), (order.Status, order.CancelledAt));
        Assert.AreEqual((OrderStatus.Placed, OrderStatus.Cancelled, true), (order.Events[^1].StatusFrom, order.Events[^1].StatusTo, order.Events[^1].IsVisibleToPayer));
        Assert.AreEqual(order.Id, order.DomainEvents.OfType<ExpiredOrderDomainEvent>().Single().OrderId);
    }

    [TestMethod]
    public void AnIncidentIsExplainedWhenItStartsAndWhenItEnds()
    {
        Assert.AreEqual(ComgasErrors.NoteRequired, Error(() => InStatus(OrderStatus.Paid).ChangeStatus(OrderStatus.Incident, null, DateTime.UtcNow)));
        Assert.AreEqual(ComgasErrors.NoteRequired, Error(() => InStatus(OrderStatus.Incident).ChangeStatus(OrderStatus.InWarehouse, " ", DateTime.UtcNow)));
    }

    [TestMethod]
    public void InternalNotesAreKeptInAnyStatusAndHiddenFromThePayer()
    {
        var order = InStatus(OrderStatus.Delivered);

        order.AddNote(" Llamé y no contesta ");

        Assert.AreEqual(OrderStatus.Delivered, order.Status);
        Assert.AreEqual(OrderEventType.Note, order.Events[^1].Type);
        Assert.AreEqual("Llamé y no contesta", order.Events[^1].Note);
        Assert.IsFalse(order.Events[^1].IsVisibleToPayer);
        Assert.AreEqual(ComgasErrors.NoteRequired, Error(() => order.AddNote(" ")));
    }

    [TestMethod]
    public void AnOrderReadyForMoreThan72HoursIsMarkedOnceAndStartsAgainAfterAnIncident()
    {
        var at = new DateTime(2027, 1, 10, 10, 0, 0, DateTimeKind.Utc);
        var order = InStatus(OrderStatus.InWarehouse);
        Assert.IsFalse(order.MarkAsNotCollected(at));
        Assert.IsFalse(InStatus(OrderStatus.ReadyForPickup).MarkAsNotCollected(at), "Sin fecha de recogida no se sabe.");
        order.ChangeStatus(OrderStatus.ReadyForPickup, null, at);

        Assert.IsFalse(order.MarkAsNotCollected(at.AddHours(71)));
        Assert.IsTrue(order.MarkAsNotCollected(at.AddHours(72)));
        Assert.IsFalse(order.MarkAsNotCollected(at.AddHours(80)), "Solo una vez.");
        Assert.AreEqual(1, order.DomainEvents.OfType<NotCollectedOrderDomainEvent>().Count());
        Assert.AreEqual(at.AddHours(72), order.NotCollectedAt);
        Assert.AreEqual(OrderEventType.NotCollected, order.Events[^1].Type);
        Assert.IsFalse(order.Events[^1].IsVisibleToPayer);

        order.ChangeStatus(OrderStatus.Incident, "Válvula", at.AddHours(90));
        order.ChangeStatus(OrderStatus.ReadyForPickup, "Cambiada", at.AddHours(100));
        Assert.IsNull(order.NotCollectedAt);
        Assert.IsFalse(order.MarkAsNotCollected(at.AddHours(171)));
        Assert.IsTrue(order.MarkAsNotCollected(at.AddHours(172)));
    }

    [TestMethod]
    public void ALaterPickupDateIsKeptWhenTheOrderGetsReady()
    {
        var at = new DateTime(2027, 1, 10, 10, 0, 0, DateTimeKind.Utc);
        var order = InStatus(OrderStatus.InWarehouse);
        typeof(Order).GetProperty(nameof(Order.PickupAvailableFrom))!.SetValue(order, at.AddDays(1));

        order.ChangeStatus(OrderStatus.ReadyForPickup, null, at);

        Assert.AreEqual(at.AddDays(1), order.PickupAvailableFrom);
    }

    [TestMethod]
    [DataRow(OrderStatus.Paid, 49, true)]
    [DataRow(OrderStatus.InWarehouse, 49, true)]
    [DataRow(OrderStatus.Paid, 48, false)]
    [DataRow(OrderStatus.ReadyForPickup, 49, false)]
    [DataRow(OrderStatus.Placed, 49, false)]
    public void PaidOrdersAreDelayedAfter48HoursWithoutMoving(OrderStatus status, int hours, bool expected)
    {
        var now = new DateTime(2027, 1, 10, 10, 0, 0, DateTimeKind.Utc);

        Assert.AreEqual(expected, Order.IsDelayed(status, now.AddHours(-hours), now));
    }

    [TestMethod]
    public void ContactAttemptsAreKeptWithTheirChannelResultAndNote()
    {
        var order = InStatus(OrderStatus.ReadyForPickup);

        order.RegisterContactAttempt(new ContactAttempt(ContactChannel.WhatsApp, ContactResult.WillCollect), " Viene mañana ");
        Assert.AreEqual("Viene mañana", order.Events[^1].Note);
        order.RegisterContactAttempt(new ContactAttempt(ContactChannel.Phone, ContactResult.NoAnswer), " ");

        var last = order.Events[^1];
        Assert.AreEqual(OrderEventType.ContactAttempt, last.Type);
        Assert.AreEqual(new ContactAttempt(ContactChannel.Phone, ContactResult.NoAnswer), ContactAttempt.Parse(last.EventData!));
        Assert.IsNull(last.Note);
        Assert.IsFalse(last.IsVisibleToPayer);
        Assert.AreEqual(OrderStatus.ReadyForPickup, order.Status);
    }

    [TestMethod]
    public void OrdersAreNeverDeleted()
    {
        var (order, _) = Order.Place(ReservationCode.Generate(), Contract(), Point(Cylinder), Collector, [(Cylinder, 1)], 0, Payer, "es", "v", Guid.CreateVersion7(), Guid.CreateVersion7());

        Assert.ThrowsException<ComgasException>(order.Delete);
        Assert.IsNotNull(order.CustomerUserId);
    }

    [TestMethod]
    public void ReservationCodesAvoidConfusingCharacters()
    {
        var code = ReservationCode.Generate();

        Assert.AreEqual(10, code.Value.Length);
        Assert.IsTrue(code.Value.All(ReservationCode.Alphabet.Contains));
        Assert.IsTrue(ReservationCode.TryParse(code.Value.ToLowerInvariant(), out var parsed));
        Assert.AreEqual(code, parsed);
        Assert.IsFalse(ReservationCode.TryParse("ABCDEFGH10", out _));
        Assert.IsFalse(ReservationCode.TryParse(null, out _));
        Assert.ThrowsException<FormatException>(() => ReservationCode.Parse("O0O0O0O0O0"));
        Assert.AreEqual(code.Value, ReservationCode.Parse(code.Value).ToString());
    }

    [TestMethod]
    public void CylindersChangeHandsOnlyBetweenTheirContractAndTheWarehouse()
    {
        var cylinder = Comgas.Domain.Cylinders.Cylinder.Register(" ab-1 ", 10, 12.5m);
        var owner = Guid.CreateVersion7();
        var order = Guid.CreateVersion7();

        var notHeld = Assert.ThrowsException<ComgasException>(() => cylinder.ReturnFrom(owner));
        cylinder.AssignTo(owner, null);
        cylinder.AssignTo(owner, order);
        var otherOwner = Assert.ThrowsException<ComgasException>(() => cylinder.AssignTo(Guid.CreateVersion7(), null));
        var wrongReturn = Assert.ThrowsException<ComgasException>(() => cylinder.ReturnFrom(Guid.CreateVersion7()));
        cylinder.ReturnFrom(owner);

        Assert.AreEqual("AB-1", cylinder.SerialNumber);
        Assert.AreEqual(order, cylinder.LastOrderId);
        Assert.IsNull(cylinder.ContractId);
        Assert.AreEqual(ComgasErrors.CylinderHeldByAnotherContract, otherOwner.ErrorType);
        Assert.AreEqual(ComgasErrors.CylinderHeldByAnotherContract, wrongReturn.ErrorType);
        Assert.AreEqual(ComgasErrors.CylinderHeldByAnotherContract, notHeld.ErrorType);
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => Comgas.Domain.Cylinders.Cylinder.Register("X", 9, 12));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => Comgas.Domain.Cylinders.Cylinder.Register("X", 10, 31));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => Comgas.Domain.Cylinders.Cylinder.Register("X", 10, 4.9m));
    }

    /// <summary>El pago y la entrega todavía no están en el dominio: el estado de partida se pone a mano.</summary>
    private static Order InStatus(OrderStatus status)
    {
        var (order, _) = Order.Place(ReservationCode.Generate(), Contract(), Point(Cylinder), Collector, [(Cylinder, 1)], 0, Payer, "es", "v", Guid.CreateVersion7(), null);
        typeof(Order).GetProperty(nameof(Order.Status))!.SetValue(order, status);
        return order;
    }

    // Acepta también las subclases (ConflictException…), que ThrowsException rechaza.
    private static ComgasErrorType Error(Action action)
    {
        try
        {
            action();
        }
        catch (ComgasException exception)
        {
            return exception.ErrorType;
        }

        throw new AssertFailedException("Expected a ComgasException.");
    }

    private static Contract Contract() =>
        Comgas.Domain.Contracts.Contract.Create(
            ContractNumber.Create(2027, 1),
            new ContractDetails("María Pérez García", new NationalId("85010112345"), new PhoneNumber("+5351234567"), "maria@example.com", Guid.CreateVersion7(), "Calle 1", "es"),
            true,
            "2026-12",
            DateTime.UtcNow,
            Guid.CreateVersion7());

    private static PickupPoint Point(params Product[] products)
    {
        var municipality = new Municipality(Guid.CreateVersion7(), Guid.CreateVersion7(), "Cruces");
        municipality.Activate();
        return PickupPoint.Create(
            "CFG-CRU",
            municipality,
            new PickupPointData("COMGAS Cruces", "Calle 1", null, null, [new OpeningHours(WeekDay.Tuesday, new TimeOnly(8, 0), new TimeOnly(16, 0))], [.. products.Select(product => product.Id)], 1, true));
    }
}
