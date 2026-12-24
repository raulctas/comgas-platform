using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Comgas.Application.Business.Payments;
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
        Assert.IsTrue((await Order(client, code)).GetProperty("canRetryPayment").GetBoolean());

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
