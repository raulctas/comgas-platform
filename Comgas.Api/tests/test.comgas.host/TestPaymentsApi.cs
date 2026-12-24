using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Comgas.Application.Business.Emails;
using Comgas.Application.Business.Orders;
using Comgas.Application.Business.Payments;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.Domain.Emails;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;
using Comgas.Infrastructure.Payments;
using Comgas.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Comgas.Host.Tests;

/// <summary>HU-07 (pagar), con la pasarela simulada: aprobar, rechazar y reintentar, notificaciones repetidas y firmas falsas.</summary>
[TestClass]
public sealed class TestPaymentsApi
{
    private static readonly ComgasApiFactory Factory = new();

    [ClassCleanup]
    public static void DisposeFactory() => Factory.Dispose();

    [TestMethod]
    public async Task ARejectedPaymentIsRetriedAndTheOrderIsPaidOnce()
    {
        using var client = await Factory.CreateCustomerClient();
        var number = await TestOrdersApi.NewContract(client);
        var options = await Json(await client.GetAsync(Relative($"contracts/{number}/purchase-options")), HttpStatusCode.OK);
        Assert.IsTrue(options.GetProperty("isPaymentAvailable").GetBoolean());
        var code = await PlaceOrder(client, number);
        var placed = await Order(client, code);
        Assert.IsTrue(placed.GetProperty("canRetryPayment").GetBoolean());
        Assert.AreEqual(placed.GetProperty("createdAt").GetDateTime().AddHours(24), placed.GetProperty("paymentDueAt").GetDateTime());

        var rejected = await Start(client, code);
        await Complete(client, rejected, false, HttpStatusCode.NoContent);
        Assert.AreEqual("Placed", (await Order(client, code)).GetProperty("status").GetString());
        await Complete(client, rejected, true, HttpStatusCode.Conflict);

        // Dos intentos a la vez (dos pestañas): paga el primero y el segundo queda apuntado para devolverlo.
        var paid = await Start(client, code);
        var duplicated = await Start(client, code);
        await Complete(client, paid, true, HttpStatusCode.NoContent);
        await Complete(client, paid, true, HttpStatusCode.NoContent);
        await Complete(client, duplicated, true, HttpStatusCode.NoContent);

        var order = await Order(client, code);
        Assert.AreEqual("Paid", order.GetProperty("status").GetString());
        Assert.IsFalse(order.GetProperty("canRetryPayment").GetBoolean());
        Assert.AreNotEqual(JsonValueKind.Null, order.GetProperty("paidAt").ValueKind);
        CollectionAssert.AreEqual(new[] { "Placed", "Paid" }, order.GetProperty("timeline").EnumerateArray().Select(item => item.GetProperty("status").GetString()).ToArray());
        using var again = await client.PostAsync(Relative($"orders/{code}/payments"), null);
        Assert.AreEqual("OrderInvalidStatusTransition", (await Json(again, HttpStatusCode.Conflict)).GetProperty("code").GetString());

        await using var scope = Factory.Services.CreateAsyncScope();
        var saved = (await scope.ServiceProvider.GetRequiredService<IOrderRepository>().FindByReservationCode(ReservationCode.Parse(code), CancellationToken.None))!;
        var notes = saved.Events.Where(item => item.Type == OrderEventType.Note).ToList();
        StringAssert.Contains(notes.Single().Note, $"FAKE-{duplicated:N}");
        var payments = await scope.ServiceProvider.GetRequiredService<ComgasDbContext>().Set<Payment>().AsNoTracking().Where(item => item.OrderId == saved.Id).ToListAsync();
        CollectionAssert.AreEquivalent(new[] { PaymentStatus.Failed, PaymentStatus.Succeeded, PaymentStatus.Succeeded }, payments.Select(item => item.Status).ToArray());
        Assert.IsTrue(payments.All(item => item.Amount.Amount == 105m && item.CompletedAt is not null && item.ProviderNotification is not null));
    }

    [TestMethod]
    public async Task APaidOrderHasAPickupCodeThatOnlyItsBuyerSeesAndThatIsSentByEmail()
    {
        using var client = await Factory.CreateCustomerClient();
        var code = await PlaceOrder(client, await TestOrdersApi.NewContract(client));
        var url = Relative($"orders/{code}/pickup-code");
        using var unpaid = await client.GetAsync(url);
        Assert.AreEqual(HttpStatusCode.NotFound, unpaid.StatusCode);
        await Complete(client, await Start(client, code), true, HttpStatusCode.NoContent);

        var order = await Order(client, code);
        Assert.IsTrue(order.GetProperty("hasPickupCode").GetBoolean());
        Assert.AreEqual(JsonValueKind.Null, order.GetProperty("paymentDueAt").ValueKind);
        using var response = await client.GetAsync(url);
        Assert.IsTrue(response.Headers.CacheControl!.NoStore);
        var pickup = await Json(response, HttpStatusCode.OK);
        StringAssert.StartsWith(pickup.GetProperty("qrSvg").GetString(), "<svg");
        var verificationCode = pickup.GetProperty("verificationCode").GetString()!;
        Assert.AreEqual(6, verificationCode.Length);
        Assert.IsTrue(pickup.GetProperty("pickupAvailableFrom").GetDateTime() >= order.GetProperty("paidAt").GetDateTime().AddHours(24));
        using var other = await Factory.CreateCustomerClient();
        using var foreign = await other.GetAsync(url);
        Assert.AreEqual(HttpStatusCode.NotFound, foreign.StatusCode);

        // El correo lleva el QR incrustado y el código; guardado en el pedido va cifrado.
        await using var scope = Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ComgasDbContext>();
        var emails = await Emails(context, EmailTemplateCode.OrderPaid, code);
        Assert.AreNotEqual(0, emails.Count);
        var rendered = scope.ServiceProvider.GetRequiredService<IEmailRenderer>().Render(emails[0].TemplateCode, emails[0].LanguageCode, emails[0].TemplateData);
        StringAssert.Contains(rendered.HtmlBody, "cid:qr");
        StringAssert.Contains(rendered.TextBody, verificationCode);
        var provider = scope.ServiceProvider.GetServices<IEmailAttachmentProvider>().Single(item => item.Kind == emails[0].AttachmentKind);
        Assert.AreEqual("qr", (await provider.GetAttachments(emails[0], CancellationToken.None)).Single().ContentId);
        var saved = (await scope.ServiceProvider.GetRequiredService<IOrderRepository>().FindByReservationCode(ReservationCode.Parse(code), CancellationToken.None))!;
        Assert.IsFalse(saved.ProtectedPickupCode!.Contains(verificationCode, StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task OrdersThatNobodyPaysInADayAreCancelledUnlessTheyAreBeingPaid()
    {
        using var client = await Factory.CreateCustomerClient();
        var number = await TestOrdersApi.NewContract(client);
        var forgotten = await PlaceOrder(client, number);
        var paying = await PlaceOrder(client, number);
        var recent = await PlaceOrder(client, number);
        var paymentId = await Start(client, paying);
        await using var scope = Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ComgasDbContext>();
        List<ReservationCode> old = [ReservationCode.Parse(forgotten), ReservationCode.Parse(paying)];
        await context.Set<Order>().Where(order => old.Contains(order.ReservationCode))
            .ExecuteUpdateAsync(change => change.SetProperty(order => order.CreatedAt, DateTime.UtcNow.AddHours(-25)));

        Assert.AreEqual(1, (await scope.ServiceProvider.GetRequiredService<ICommandSender>().Send(new ExpireUnpaidOrdersCommand(), CancellationToken.None)).Cancelled);

        var cancelled = await Order(client, forgotten);
        Assert.AreEqual("Cancelled", cancelled.GetProperty("status").GetString());
        Assert.IsFalse(cancelled.GetProperty("canRetryPayment").GetBoolean());
        Assert.AreEqual("Placed", (await Order(client, recent)).GetProperty("status").GetString());
        await Complete(client, paymentId, true, HttpStatusCode.NoContent);
        Assert.AreEqual("Paid", (await Order(client, paying)).GetProperty("status").GetString());
        var email = (await Emails(context, EmailTemplateCode.OrderCancelled, forgotten)).Single();
        var rendered = scope.ServiceProvider.GetRequiredService<IEmailRenderer>().Render(email.TemplateCode, "es", email.TemplateData);
        StringAssert.Contains(rendered.TextBody, "No se te ha cobrado nada.");
    }

    [TestMethod]
    public async Task OnlyTheBuyerStartsThePaymentAndOnlyTheGatewayConfirmsIt()
    {
        using var client = await Factory.CreateCustomerClient();
        var code = await PlaceOrder(client, await TestOrdersApi.NewContract(client));
        using var other = await Factory.CreateCustomerClient();
        using var foreign = await other.PostAsync(Relative($"orders/{code}/payments"), null);
        Assert.AreEqual(HttpStatusCode.NotFound, foreign.StatusCode);

        var paymentId = await Start(client, code);
        await using var scope = Factory.Services.CreateAsyncScope();
        var payment = await scope.ServiceProvider.GetRequiredService<IPaymentRepository>().GetById(paymentId, CancellationToken.None);
        var notification = scope.ServiceProvider.GetRequiredService<FakePaymentGateway>().Notify(payment, true);
        using var gateway = Factory.CreateHttpsClient();

        using var forged = await gateway.SendAsync(Notification(notification.Body, "0000"));
        Assert.AreEqual("InvalidSignature", (await Json(forged, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        Assert.AreEqual("Placed", (await Order(client, code)).GetProperty("status").GetString());
        using var signed = await gateway.SendAsync(Notification(notification.Body, notification.Headers[FakePaymentGateway.SignatureHeader]));
        Assert.AreEqual(HttpStatusCode.OK, signed.StatusCode);
        Assert.AreEqual("Paid", (await Order(client, code)).GetProperty("status").GetString());
    }

    [TestMethod]
    public async Task WithoutAGatewayNothingCanBePaid()
    {
        await using var factory = new ComgasApiFactory();
        await using var closed = factory.WithWebHostBuilder(builder => builder.UseSetting("PaymentGateway:Provider", string.Empty));
        using var client = await Factory.CreateCustomerClient();
        var code = await PlaceOrder(client, await TestOrdersApi.NewContract(client));
        var paymentId = await Start(client, code);

        await using var scope = closed.Services.CreateAsyncScope();
        Assert.IsFalse(scope.ServiceProvider.GetRequiredService<IPaymentGateway>().IsAvailable);
        await Assert.ThrowsExceptionAsync<Comgas.BuildingBlocks.Domain.Exceptions.NotFoundException>(() =>
            scope.ServiceProvider.GetRequiredService<FakePayments>().CompleteAsync(paymentId, true, CancellationToken.None));
    }

    /// <summary>Los correos en cola sobre un pedido.</summary>
    private static async Task<List<OutboxEmail>> Emails(ComgasDbContext context, string templateCode, string code) =>
        [.. (await context.Set<OutboxEmail>().AsNoTracking().Where(item => item.TemplateCode == templateCode).ToListAsync())
            .Where(item => item.TemplateData.Contains(code, StringComparison.Ordinal))];

    private static HttpRequestMessage Notification(string body, string signature)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, Relative("payment-notifications")) { Content = new StringContent(body) };
        request.Headers.Add(FakePaymentGateway.SignatureHeader, signature);
        return request;
    }

    private static async Task<string> PlaceOrder(HttpClient client, string number)
    {
        var order = TestOrdersApi.Order(number, await TestOrdersApi.ProductId(client, "cilindro-nuevo-10kg"), 1);
        return (await Json(await client.PostAsJsonAsync(Relative("orders"), order), HttpStatusCode.Created)).GetProperty("reservationCode").GetString()!;
    }

    private static async Task<JsonElement> Order(HttpClient client, string code) =>
        await Json(await client.GetAsync(Relative($"orders/{code}")), HttpStatusCode.OK);

    private static async Task<Guid> Start(HttpClient client, string code)
    {
        var url = (await Json(await client.PostAsync(Relative($"orders/{code}/payments"), null), HttpStatusCode.Created)).GetProperty("url").GetString()!;
        return Guid.Parse(url["/test-payment/".Length..url.IndexOf('?', StringComparison.Ordinal)]);
    }

    private static async Task Complete(HttpClient client, Guid paymentId, bool succeeded, HttpStatusCode expected)
    {
        using var response = await client.PutAsJsonAsync(Relative($"fake-payments/{paymentId}/result"), new { Succeeded = succeeded });
        Assert.AreEqual(expected, response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    private static Uri Relative(string path) => new(path, UriKind.Relative);

    private static async Task<JsonElement> Json(HttpResponseMessage response, HttpStatusCode expected)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.AreEqual(expected, response.StatusCode, text);
        return JsonDocument.Parse(text).RootElement;
    }
}
