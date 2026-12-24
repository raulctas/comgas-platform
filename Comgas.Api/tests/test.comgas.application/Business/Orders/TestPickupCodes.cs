using System.Text.Json;
using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Contracts;
using Comgas.Application.Business.Orders;
using Comgas.Application.Business.Orders.Events;
using Comgas.Application.Business.Security;
using Comgas.Application.Tests.Business.Contracts;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain.Contracts;
using Comgas.Domain.Emails;
using Comgas.Domain.Orders;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Users;
using Microsoft.Extensions.Options;
using Moq;

namespace Comgas.Application.Tests.Business.Orders;

[TestClass]
public sealed class TestGetOrderPickupCodeQueryHandler : ComgasTesterBase<GetOrderPickupCodeQueryHandler>
{
    private readonly Guid _owner = Guid.CreateVersion7();
    private readonly Order _order;

    public TestGetOrderPickupCodeQueryHandler()
    {
        _order = OrderEmailSamples.Order(customerUserId: _owner);
        GetMock<IUserContextProvider>().SetupGet(users => users.UserId).Returns(_owner);
        GetMock<IOrderRepository>().Setup(orders => orders.FindByReservationCode(_order.ReservationCode, CancellationToken)).ReturnsAsync(_order);
        GetMock<ISecretProtector>().Setup(protector => protector.Unprotect("cifrado")).Returns("CG1.contenido.ABC234");
        GetMock<IQrCodeRenderer>().Setup(qr => qr.Svg("CG1.contenido")).Returns("<svg/>");
        GetMock<ICatalogReadRepository>();
    }

    private GetOrderPickupCodeQuery Query => new(_order.ReservationCode.Value, null);

    [TestMethod]
    public async Task APaidOrderHasItsQrAndWhereToUseIt()
    {
        var point = OrderEmailSamples.Point();
        await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.Handle(Query, CancellationToken), "Sin pagar.");
        _order.MarkAsPaid(Now, Now.AddDays(1), "cifrado", "R-1");
        await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.Handle(Query, CancellationToken), "Sin punto.");
        GetMock<ICatalogReadRepository>().Setup(catalog => catalog.FindPickupPoint(_order.PickupPointId, CancellationToken)).ReturnsAsync(point);

        Assert.AreEqual(new PickupCodeDto("<svg/>", "ABC234", Now.AddDays(1), point), await Sut.Handle(Query, CancellationToken));

        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
        Assert.ThrowsException<ArgumentNullException>(() => new PickupCodes(null!).Find(null!));
    }
}

[TestClass]
public sealed class TestPickupCodeAttachmentProvider : ComgasTesterBase<PickupCodeAttachmentProvider>
{
    [TestMethod]
    public async Task TheQrIsDrawnWhenTheEmailIsSentAndOnlyWhileItWorks()
    {
        var order = OrderEmailSamples.Order();
        order.MarkAsPaid(Now, Now, "cifrado", "R-1");
        GetMock<IOrderRepository>().Setup(orders => orders.FindByReservationCode(order.ReservationCode, CancellationToken)).ReturnsAsync(order);
        GetMock<ISecretProtector>().Setup(protector => protector.Unprotect("cifrado")).Returns("CG1.contenido.ABC234");
        GetMock<IQrCodeRenderer>().Setup(qr => qr.Png("CG1.contenido")).Returns([1, 2]);
        var email = Email(order.ReservationCode);

        var image = (await Sut.GetAttachments(email, CancellationToken)).Single();
        Assert.AreEqual((PickupCodeAttachmentProvider.AttachmentKind, "qr", "image/png", 2), (Sut.Kind, image.ContentId, image.ContentType, image.Content.Length));

        OrderEmailSamples.Set(order, nameof(Order.Status), OrderStatus.Delivered);
        Assert.AreEqual(0, (await Sut.GetAttachments(email, CancellationToken)).Count);
        await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.GetAttachments(Email(ReservationCode.Generate()), CancellationToken));
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.GetAttachments(null!, CancellationToken));
    }

    private static OutboxEmail Email(ReservationCode code) =>
        OutboxEmail.Queue("ana@example.com", EmailTemplateCode.OrderPaid, "es", JsonSerializer.Serialize(new { reservationCode = code.Value }));
}

[TestClass]
public sealed class TestQueuePaidEmailWhenPaidOrderDomainEventHandler : ComgasTesterBase<QueuePaidEmailWhenPaidOrderDomainEventHandler>
{
    [TestMethod]
    public async Task ThePayerAndTheHolderReceiveThePickupCode()
    {
        var queued = new List<OutboxEmail>();
        var order = OrderEmailSamples.Order();
        order.MarkAsPaid(Now, new DateTime(2026, 12, 14, 15, 30, 0, DateTimeKind.Utc), "cifrado", "R-1");
        GetMock<IUserRepository>();
        GetMock<IOutboxEmailRepository>().Setup(repository => repository.Insert(It.IsAny<OutboxEmail>())).Callback<OutboxEmail>(queued.Add);
        GetMock<IOrderRepository>().Setup(orders => orders.GetById(order.Id, CancellationToken)).ReturnsAsync(order);
        GetMock<IContractRepository>().Setup(contracts => contracts.GetById(order.ContractId, CancellationToken)).ReturnsAsync(ContractSamples.Family());
        GetMock<ICatalogReadRepository>().Setup(catalog => catalog.FindPickupPoint(order.PickupPointId, CancellationToken)).ReturnsAsync(OrderEmailSamples.Point());
        GetMock<ISecretProtector>().Setup(protector => protector.Unprotect("cifrado")).Returns("CG1.contenido.ABC234");

        await Sut.Handle(new PaidOrderDomainEvent(order.Id, "R-1", Now), CancellationToken);

        Assert.AreEqual(2, queued.Count);
        Assert.IsTrue(queued.All(email => email.TemplateCode == EmailTemplateCode.OrderPaid && email.AttachmentKind == PickupCodeAttachmentProvider.AttachmentKind));
        var data = JsonSerializer.Deserialize<Dictionary<string, string>>(queued[0].TemplateData)!;
        Assert.AreEqual(("ABC234", "105.00", "14 de diciembre, 10:30"), (data["verificationCode"], data["amount"], data["pickupFrom"]));
        Assert.IsFalse(queued.Any(email => email.TemplateData.Contains("contenido", StringComparison.Ordinal)), "El contenido del QR no pasa por la cola.");
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }
}

[TestClass]
public sealed class TestQueueCommercialCopyWhenPaidOrderDomainEventHandler : ComgasTesterBase<QueueCommercialCopyWhenPaidOrderDomainEventHandler>
{
    [TestMethod]
    public async Task EveryCommercialAddressReceivesTheOrder()
    {
        var queued = new List<OutboxEmail>();
        var (order, point) = OrderEmailSamples.OrderAndPoint();
        order.MarkAsPaid(Now, Now, "cifrado", "R-1");
        GetMock<IOptions<CommercialNotificationOptions>>().SetupGet(options => options.Value).Returns(new CommercialNotificationOptions { CommercialAddresses = ["uno@comgas.example", "dos@comgas.example"] });
        GetMock<IOutboxEmailRepository>().Setup(repository => repository.Insert(It.IsAny<OutboxEmail>())).Callback<OutboxEmail>(queued.Add);
        GetMock<IOrderRepository>().Setup(orders => orders.GetById(order.Id, CancellationToken)).ReturnsAsync(order);
        GetMock<IContractRepository>().Setup(contracts => contracts.GetById(order.ContractId, CancellationToken)).ReturnsAsync(ContractSamples.Family());
        GetMock<IPickupPointRepository>().Setup(points => points.GetById(point.Id, CancellationToken)).ReturnsAsync(point);

        await Sut.Handle(new PaidOrderDomainEvent(order.Id, "R-1", Now), CancellationToken);

        CollectionAssert.AreEqual(new[] { "uno@comgas.example", "dos@comgas.example" }, queued.Select(email => email.RecipientEmail).ToArray());
        var data = JsonSerializer.Deserialize<Dictionary<string, string>>(queued[0].TemplateData)!;
        Assert.AreEqual(("1 × Cilindro", "R-1", "COMGAS Cruces"), (data["services"], data["gatewayReference"], data["pickupPointName"]));
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }
}

[TestClass]
public sealed class TestQueueCancelledEmailWhenExpiredOrderDomainEventHandler : ComgasTesterBase<QueueCancelledEmailWhenExpiredOrderDomainEventHandler>
{
    [TestMethod]
    [DataRow("es", "no se ha pagado en 24 horas")]
    [DataRow("en", "it was not paid within 24 hours")]
    public async Task OnlyThePayerIsTold(string language, string reason)
    {
        var queued = new List<OutboxEmail>();
        var order = OrderEmailSamples.Order(language: language);
        GetMock<IUserRepository>();
        GetMock<ISecretProtector>();
        GetMock<IOutboxEmailRepository>().Setup(repository => repository.Insert(It.IsAny<OutboxEmail>())).Callback<OutboxEmail>(queued.Add);
        GetMock<IOrderRepository>().Setup(orders => orders.GetById(order.Id, CancellationToken)).ReturnsAsync(order);
        GetMock<ICatalogReadRepository>().Setup(catalog => catalog.FindPickupPoint(order.PickupPointId, CancellationToken)).ReturnsAsync(OrderEmailSamples.Point());

        await Sut.Handle(new ExpiredOrderDomainEvent(order.Id, Now), CancellationToken);

        Assert.AreEqual((order.Payer.Email, EmailTemplateCode.OrderCancelled), (queued.Single().RecipientEmail, queued.Single().TemplateCode));
        Assert.AreEqual(reason, JsonSerializer.Deserialize<Dictionary<string, string>>(queued.Single().TemplateData)!["reason"]);
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }
}
