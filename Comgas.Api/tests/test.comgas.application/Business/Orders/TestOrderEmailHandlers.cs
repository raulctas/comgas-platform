using System.Text.Json;
using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Orders.Events;
using Comgas.Application.Tests.Business.Contracts;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain.Common;
using Comgas.Domain.Emails;
using Comgas.Domain.Locations;
using Comgas.Domain.Orders;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;
using Comgas.Domain.Users;
using Moq;

namespace Comgas.Application.Tests.Business.Orders;

[TestClass]
public sealed class TestQueueStatusEmailWhenChangedOrderStatusDomainEventHandler
    : ComgasTesterBase<QueueStatusEmailWhenChangedOrderStatusDomainEventHandler>
{
    private readonly List<OutboxEmail> _queued = [];

    public TestQueueStatusEmailWhenChangedOrderStatusDomainEventHandler()
    {
        GetMock<IOutboxEmailRepository>().Setup(repository => repository.Insert(It.IsAny<OutboxEmail>())).Callback<OutboxEmail>(_queued.Add);
        // Antes de crear el objeto bajo prueba, para que reciba este mismo mock.
        GetMock<IOrderRepository>();
        GetMock<IUserRepository>();
        SetPoint(OrderEmailSamples.Point());
    }

    [TestMethod]
    [DataRow(OrderStatus.InWarehouse, EmailTemplateCode.OrderInWarehouse)]
    [DataRow(OrderStatus.ReadyForPickup, EmailTemplateCode.OrderReadyForPickup)]
    [DataRow(OrderStatus.Incident, EmailTemplateCode.OrderIncident)]
    public async Task ThePayerAndTheHolderReceiveTheEmailOfTheNewStatus(OrderStatus status, string template)
    {
        var order = OrderEmailSamples.Order();

        await Sut.Handle(Event(order, status), CancellationToken);

        CollectionAssert.AreEqual(new[] { order.Payer.Email, order.Holder.Email }, _queued.Select(email => email.RecipientEmail).ToArray());
        Assert.IsTrue(_queued.All(email => email.TemplateCode == template && email.LanguageCode == "es"));
        CollectionAssert.AreEqual(new[] { "Ana Pagadora", "María Pérez García" }, _queued.Select(email => Data(email)["recipientName"]).ToArray());
        Assert.IsTrue(_queued.All(email => Data(email)["hasAccount"].Length == 0), "Sin cuenta no hay botón.");
    }

    [TestMethod]
    public async Task TheReadyEmailSaysWhereWhenAndWhoCollects()
    {
        var order = OrderEmailSamples.Order(pickup: new PickupPerson(null, "Pedro Gómez", "90010154321", "+5359999999"), refills: 2);
        OrderEmailSamples.Set(order, nameof(Order.PickupAvailableFrom), new DateTime(2026, 12, 14, 15, 30, 0, DateTimeKind.Utc));

        await Sut.Handle(Event(order, OrderStatus.ReadyForPickup), CancellationToken);

        var data = Data(_queued[0]);
        Assert.AreEqual("14 de diciembre, 10:30", data["pickupFrom"]);
        Assert.AreEqual("lunes a viernes de 08:00 a 16:00; sábado de 08:00 a 12:00; domingo de 09:00 a 12:00", data["openingHours"]);
        Assert.AreEqual("Pedro Gómez", data["collectedBy"]);
        Assert.AreEqual((string.Empty, "Pedro Gómez"), (data["onBehalfOf"], data["anotherWith"]));
        Assert.AreEqual("María Pérez García", data["holderName"]);
        Assert.AreEqual("2", data["emptyCylinders"]);
        Assert.AreEqual("COMGAS Cruces", data["pickupPointName"]);
        Assert.AreEqual("Calle 1, Cruces", data["pickupPointAddress"]);
        Assert.AreEqual("+53 43 000000", data["pickupPointPhone"]);
        Assert.AreEqual("Frente al parque", data["pickupPointDirections"]);
    }

    [TestMethod]
    public async Task TheEmailsNameTheMessengerAndWhoSendsThem()
    {
        var order = OrderEmailSamples.Order(messenger: new PickupPerson(null, "Luis Mensajero", "88020254321", "+5358888888"));

        await Sut.Handle(Event(order, OrderStatus.ReadyForPickup), CancellationToken);

        var data = Data(_queued[0]);
        Assert.AreEqual(("Luis Mensajero", "María Pérez García", string.Empty), (data["collectedBy"], data["onBehalfOf"], data["anotherWith"]));
    }

    [TestMethod]
    public async Task AnEnglishOrderIsDescribedInEnglishAndLeavesOutWhatIsUnknown()
    {
        SetPoint(OrderEmailSamples.Point() with { Address = "Calle 1, Cruces", Phone = null, Directions = null, OpeningHours = [new(WeekDay.Monday, "08:00", "16:00"), new(WeekDay.Wednesday, "08:00", "16:00")] });
        var order = OrderEmailSamples.Order(language: "en");
        OrderEmailSamples.Set(order, nameof(Order.PickupAvailableFrom), new DateTime(2026, 12, 14, 15, 30, 0, DateTimeKind.Utc));

        await Sut.Handle(Event(order, OrderStatus.ReadyForPickup), CancellationToken);

        var data = Data(_queued[0]);
        Assert.AreEqual("en", _queued[0].LanguageCode);
        Assert.AreEqual("Calle 1, Cruces", data["pickupPointAddress"], "El municipio no se repite.");
        Assert.AreEqual("December 14, 10:30", data["pickupFrom"]);
        Assert.AreEqual("Monday from 08:00 to 16:00; Wednesday from 08:00 to 16:00", data["openingHours"]);
        Assert.AreEqual("María Pérez García", data["collectedBy"]);
        Assert.IsTrue(new[] { "pickupPointPhone", "pickupPointDirections", "emptyCylinders" }.All(key => data[key].Length == 0));
    }

    [TestMethod]
    public async Task OnlyTheAccountThatBoughtItGetsTheLinkAndASharedAddressReceivesOneEmail()
    {
        var user = User.RegisterCustomer("ana@example.com", "Ana", "hash", null, "ES", "es", "v", Now);
        GetMock<IUserRepository>().Setup(users => users.FindById(user.Id, CancellationToken)).ReturnsAsync(user);

        await Sut.Handle(Event(OrderEmailSamples.Order(customerUserId: user.Id), OrderStatus.InWarehouse), CancellationToken);
        CollectionAssert.AreEqual(new[] { "1", string.Empty }, _queued.Select(email => Data(email)["hasAccount"]).ToArray());

        _queued.Clear();
        await Sut.Handle(Event(OrderEmailSamples.Order(payerEmail: ContractSamples.Family().Email.ToUpperInvariant(), customerUserId: Guid.CreateVersion7()), OrderStatus.InWarehouse), CancellationToken);
        Assert.AreEqual("Ana Pagadora", Data(_queued.Single())["recipientName"]);
        Assert.AreEqual(string.Empty, Data(_queued.Single())["hasAccount"], "La cuenta ya no existe.");
    }

    [TestMethod]
    public async Task HandleNeedsTheEventAndThePickupPoint()
    {
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => new OrderEmails(null!, null!, null!, null!, null!).Queue(null!, EmailTemplateCode.OrderIncident, CancellationToken));
        SetPoint(null);
        await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.Handle(Event(OrderEmailSamples.Order(), OrderStatus.Incident), CancellationToken));
    }

    private void SetPoint(PickupPointDto? point) =>
        GetMock<ICatalogReadRepository>().Setup(catalog => catalog.FindPickupPoint(It.IsAny<Guid>(), CancellationToken)).ReturnsAsync(point);

    private ChangedOrderStatusDomainEvent Event(Order order, OrderStatus status)
    {
        GetMock<IOrderRepository>().Setup(orders => orders.GetById(order.Id, CancellationToken)).ReturnsAsync(order);
        return new ChangedOrderStatusDomainEvent(order.Id, status, Now);
    }

    private static Dictionary<string, string> Data(OutboxEmail email) => JsonSerializer.Deserialize<Dictionary<string, string>>(email.TemplateData)!;
}

[TestClass]
public sealed class TestQueueNotCollectedEmailWhenNotCollectedOrderDomainEventHandler
    : ComgasTesterBase<QueueNotCollectedEmailWhenNotCollectedOrderDomainEventHandler>
{
    [TestMethod]
    public async Task HandleRemindsThePayerAndTheHolder()
    {
        var order = OrderEmailSamples.Order();
        var queued = new List<OutboxEmail>();
        GetMock<IUserRepository>();
        GetMock<IOutboxEmailRepository>().Setup(repository => repository.Insert(It.IsAny<OutboxEmail>())).Callback<OutboxEmail>(queued.Add);
        GetMock<IOrderRepository>().Setup(orders => orders.GetById(order.Id, CancellationToken)).ReturnsAsync(order);
        GetMock<ICatalogReadRepository>().Setup(catalog => catalog.FindPickupPoint(order.PickupPointId, CancellationToken)).ReturnsAsync(OrderEmailSamples.Point());

        await Sut.Handle(new NotCollectedOrderDomainEvent(order.Id, Now), CancellationToken);

        Assert.AreEqual(2, queued.Count);
        Assert.IsTrue(queued.All(email => email.TemplateCode == EmailTemplateCode.OrderNotCollected));
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }
}

internal static class OrderEmailSamples
{
    public static PickupPointDto Point() => new(
        Guid.CreateVersion7(), "CFG-CRU", "COMGAS Cruces", false, "Cruces", "Cienfuegos", "Calle 1", "Frente al parque", "+53 43 000000",
        [
            .. new[] { WeekDay.Monday, WeekDay.Tuesday, WeekDay.Wednesday, WeekDay.Thursday, WeekDay.Friday }.Select(day => new OpeningHourDto(day, "08:00", "16:00")),
            new(WeekDay.Saturday, "08:00", "12:00"),
            new(WeekDay.Sunday, "09:00", "12:00"),
        ],
        [], [], [], [], null, null);

    public static (Order Order, PickupPoint Point) OrderAndPoint() => Create("ana@example.com", "es", null, null, 0);

    public static Order Order(string payerEmail = "ana@example.com", string language = "es", Guid? customerUserId = null, PickupPerson? pickup = null, int refills = 0, PickupPerson? messenger = null) =>
        Create(payerEmail, language, customerUserId, pickup, refills, messenger).Order;

    private static (Order Order, PickupPoint Point) Create(string payerEmail, string language, Guid? customerUserId, PickupPerson? pickup, int refills, PickupPerson? messenger = null)
    {
        var product = refills > 0
            ? Product.Create("recarga-10kg", new("Recarga", "Recarga", string.Empty, string.Empty), ProductType.Refill, 10, Money.Dollars(39), 1)
            : Product.Create("cilindro-nuevo-10kg", new("Cilindro", "Cilindro", string.Empty, string.Empty), ProductType.NewCylinderWithGas, 10, Money.Dollars(105), 1);
        var municipality = new Municipality(ContractSamples.Municipality, ContractSamples.Province, "Cruces");
        municipality.Activate();
        var point = PickupPoint.Create("CFG-CRU", municipality, new PickupPointData("COMGAS Cruces", "Calle 1", null, null, [new OpeningHours(WeekDay.Tuesday, new TimeOnly(8, 0), new TimeOnly(16, 0))], [product.Id], 1, true));
        return (Domain.Orders.Order.Place(ReservationCode.Generate(), ContractSamples.Family(), point, pickup ?? new PickupPerson(null, "María Pérez García", "85010112345", "+5351234567"), [(product, Math.Max(refills, 1))], refills, new PayerDetails("Ana Pagadora", payerEmail, null, "ES"), language, "v", Guid.CreateVersion7(), customerUserId, messenger).Order, point);
    }

    public static void Set(Order order, string property, object value) => typeof(Order).GetProperty(property)!.SetValue(order, value);
}
