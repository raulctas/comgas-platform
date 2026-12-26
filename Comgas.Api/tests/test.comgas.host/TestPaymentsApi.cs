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

    /// <summary>
    /// Las pruebas van en paralelo y WebApplicationFactory puede arrancar dos veces si dos lo piden a la vez: cada
    /// arranque firma los pagos con su propia clave.
    /// </summary>
    [ClassInitialize]
    public static void StartFactory(TestContext context) => _ = Factory.Server;

    [ClassCleanup]
    public static void DisposeFactory() => Factory.Dispose();

    [TestMethod]
    public async Task ARejectedPaymentIsRetriedAndTheOrderIsPaidOnce()
    {
        using var client = await Factory.CreateCustomerClient();
        var contact = await ComgasApiFactory.NewContact(client);
        var options = await Json(await client.GetAsync(Relative("purchase-options")), HttpStatusCode.OK);
        Assert.IsTrue(options.GetProperty("isPaymentAvailable").GetBoolean());
        var code = await PlaceOrder(client, contact);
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
        var code = await PlaceOrder(client, await ComgasApiFactory.NewContact(client));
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
    public async Task AManagerDeliversWithTheCodeAndTheCylinderCanBeRefilledLater()
    {
        using var client = await Factory.CreateCustomerClient();
        using var manager = Factory.CreateHttpsClient();
        using var signIn = await manager.GetAsync(Relative("probe/sign-in/Manager"));
        await ComgasApiFactory.RefreshToken(manager);
        var contact = await ComgasApiFactory.NewContact(client);
        var serial = $"T-{Guid.CreateVersion7():N}"[..20].ToUpperInvariant();

        async Task<(string Code, string VerificationCode)> ReadyOrder(string slug)
        {
            var form = TestOrdersApi.Order(contact, await TestOrdersApi.ProductId(client, slug), 1);
            var code = (await Json(await client.PostAsJsonAsync(Relative("orders"), form), HttpStatusCode.Created)).GetProperty("reservationCode").GetString()!;
            await Complete(client, await Start(client, code), true, HttpStatusCode.NoContent);
            var pickup = await Json(await client.GetAsync(Relative($"orders/{code}/pickup-code")), HttpStatusCode.OK);
            foreach (var status in new[] { "InWarehouse", "ReadyForPickup" })
            {
                var version = (await Json(await manager.GetAsync(Relative($"management/orders/{code}")), HttpStatusCode.OK)).GetProperty("rowVersion").GetInt32();
                await Json(await manager.PostAsJsonAsync(Relative($"management/orders/{code}/status-changes"), new { TargetStatus = status, RowVersion = version }), HttpStatusCode.OK);
            }

            return (code, pickup.GetProperty("verificationCode").GetString()!);
        }

        async Task<JsonElement> Verify(string code, string verificationCode, HttpStatusCode expected) =>
            await Json(await manager.PostAsJsonAsync(Relative("management/pickup-codes/verifications"), new { ReservationCode = code, VerificationCode = verificationCode }), expected);

        async Task<JsonElement> Deliver(string code, object form, HttpStatusCode expected) =>
            await Json(await manager.PostAsJsonAsync(Relative($"management/orders/{code}/deliveries"), form), expected);

        async Task PaidADayAgo(string code)
        {
            await using var paidScope = Factory.Services.CreateAsyncScope();
            var reservationCode = ReservationCode.Parse(code);
            var paidAt = DateTime.UtcNow.AddHours(-25);
            await paidScope.ServiceProvider.GetRequiredService<ComgasDbContext>().Set<Order>()
                .Where(order => order.ReservationCode == reservationCode)
                .ExecuteUpdateAsync(update => update.SetProperty(order => order.PaidAt, paidAt));
        }

        var (first, firstCode) = await ReadyOrder("cilindro-nuevo-10kg");
        Assert.AreEqual("PickupNotYetAvailable", (await Verify(first, firstCode, HttpStatusCode.Conflict)).GetProperty("code").GetString());
        await PaidADayAgo(first);
        Assert.AreEqual("PickupCodeMismatch", (await Verify(first, "XXXXXX", HttpStatusCode.Conflict)).GetProperty("code").GetString());
        var verified = await Verify(first, firstCode, HttpStatusCode.OK);
        Assert.AreEqual(1, verified.GetProperty("cylindersToDeliverQuantity").GetInt32());
        Assert.AreEqual("85010112345", verified.GetProperty("order").GetProperty("fullPickupPerson").GetProperty("nationalId").GetString());
        var rowVersion = verified.GetProperty("order").GetProperty("rowVersion").GetInt32();
        object Form(object[] delivered, string[] returned, string verificationCode, int version, bool checks = true) =>
            new { VerificationCode = verificationCode, DeliveredCylinders = delivered, ReturnedCylinderSerialNumbers = returned, ChecksConfirmed = checks, RowVersion = version, Collector = new { FullName = "Otra Persona", NationalId = "87020254321" } };

        await Deliver(first, Form([], [], firstCode, rowVersion, checks: false), HttpStatusCode.BadRequest);
        var noTare = await Deliver(first, Form([new { SerialNumber = serial, GrossWeightKilograms = 22.5 }], [], firstCode, rowVersion), HttpStatusCode.Conflict);
        Assert.AreEqual(("CylinderTareRequired", serial), (noTare.GetProperty("code").GetString(), noTare.GetProperty("details").GetProperty("serialNumber").GetString()));
        var done = await Deliver(first, Form([new { SerialNumber = serial.ToLowerInvariant(), GrossWeightKilograms = 22.5, TareWeightKilograms = 12.5 }], [], firstCode, rowVersion), HttpStatusCode.OK);
        Assert.AreEqual("Delivered", done.GetProperty("status").GetString());
        StringAssert.StartsWith(done.GetProperty("timeline").EnumerateArray().Last().GetProperty("note").GetString(), "Lo recogió Otra Persona (carné 87020254321, sin figurar en el pedido), con el carné de ");
        Assert.AreEqual("OrderAlreadyDelivered", (await Verify(first, firstCode, HttpStatusCode.Conflict)).GetProperty("code").GetString());

        // Sale con una fuga: se cambia por otro, que es el que tiene desde entonces.
        Assert.AreEqual(serial, done.GetProperty("replaceableCylinders")[0].GetString());
        var form = new
        {
            ReturnedSerialNumber = serial,
            DeliveredCylinder = new { SerialNumber = $"{serial}-R", GrossWeightKilograms = 22.5, TareWeightKilograms = 12.5 },
            Reason = "Fuga",
            RowVersion = done.GetProperty("rowVersion").GetInt32(),
        };
        var replaced = await Json(await manager.PostAsJsonAsync(Relative($"management/orders/{first}/cylinder-replacements"), form), HttpStatusCode.OK);
        serial += "-R";
        Assert.AreEqual(serial, replaced.GetProperty("replaceableCylinders").EnumerateArray().Single().GetString());
        Assert.IsFalse((await Order(client, first)).GetProperty("timeline").EnumerateArray().Any(item => item.GetProperty("type").GetString() == "CylinderReplaced"), "El cliente no ve el motivo.");

        // Ya tiene un cilindro: puede comprar la recarga y, al recogerla, lo entrega vacío.
        var (refill, refillCode) = await ReadyOrder("recarga-10kg");
        await PaidADayAgo(refill);
        var second = await Verify(refill, refillCode, HttpStatusCode.OK);
        Assert.AreEqual(serial, second.GetProperty("heldCylinders")[0].GetString());
        rowVersion = second.GetProperty("order").GetProperty("rowVersion").GetInt32();
        object[] full = [new { SerialNumber = $"{serial}-B", GrossWeightKilograms = 22.6, TareWeightKilograms = 12.5 }];
        Assert.AreEqual("ReturnedCylinderMismatch", (await Deliver(refill, Form(full, ["OTRO"], refillCode, rowVersion), HttpStatusCode.Conflict)).GetProperty("code").GetString());
        await Deliver(refill, Form(full, [serial], refillCode, rowVersion), HttpStatusCode.OK);

        await using var scope = Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ComgasDbContext>();
        var saved = (await scope.ServiceProvider.GetRequiredService<IOrderRepository>().FindByReservationCode(ReservationCode.Parse(refill), CancellationToken.None))!;
        CollectionAssert.AreEquivalent(new[] { serial, $"{serial}-B" }, saved.DeliveryCylinders.Select(item => item.SerialNumber).ToArray());
        var email = (await Emails(context, EmailTemplateCode.OrderDelivered, refill))[0];
        var rendered = scope.ServiceProvider.GetRequiredService<IEmailRenderer>().Render(email.TemplateCode, "es", email.TemplateData);
        StringAssert.Contains(rendered.TextBody, $"{serial}-B (10,1 kg)");
        using var forbidden = await client.PostAsJsonAsync(Relative("management/pickup-codes/verifications"), new { ReservationCode = refill, VerificationCode = refillCode });
        Assert.AreEqual(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }

    [TestMethod]
    public async Task AManagerCancelsAPaidOrderAndOnlyAnAdministratorRefundsIt()
    {
        using var client = await Factory.CreateCustomerClient();
        using var manager = Factory.CreateHttpsClient();
        using var signInManager = await manager.GetAsync(Relative("probe/sign-in/Manager"));
        await ComgasApiFactory.RefreshToken(manager);
        using var admin = Factory.CreateHttpsClient();
        using var signInAdmin = await admin.GetAsync(Relative("probe/sign-in/Administrator"));
        await ComgasApiFactory.RefreshToken(admin);
        var code = await PlaceOrder(client, await ComgasApiFactory.NewContact(client));

        // Pagado dos veces: el cobro de más se devuelve sin cancelar el pedido.
        var (paid, duplicated) = (await Start(client, code), await Start(client, code));
        await Complete(client, paid, true, HttpStatusCode.NoContent);
        await Complete(client, duplicated, true, HttpStatusCode.NoContent);
        var order = await Json(await admin.GetAsync(Relative($"management/orders/{code}")), HttpStatusCode.OK);
        Assert.AreEqual(210m, order.GetProperty("refundable").GetProperty("amount").GetDecimal());

        async Task<JsonElement> Refund(HttpClient user, decimal amount, JsonElement seen, HttpStatusCode expected)
        {
            using var response = await user.PostAsJsonAsync(Relative($"management/orders/{code}/refunds"), new { Amount = amount, Reason = "Motivo interno", RowVersion = seen.GetProperty("rowVersion").GetInt32() });
            return await Json(response, expected);
        }

        Assert.AreEqual("RefundNeedsCancellation", (await Refund(admin, 210, order, HttpStatusCode.Conflict)).GetProperty("code").GetString());
        await Refund(admin, 0, order, HttpStatusCode.BadRequest);
        order = await Refund(admin, 105, order, HttpStatusCode.OK);
        Assert.AreEqual("Paid", order.GetProperty("status").GetString());

        using var cancelled = await manager.PostAsJsonAsync(Relative($"management/orders/{code}/cancellations"), new { Reason = "Motivo interno", RowVersion = order.GetProperty("rowVersion").GetInt32() });
        order = await Json(cancelled, HttpStatusCode.OK);
        Assert.AreEqual(("Cancelled", false), (order.GetProperty("status").GetString(), order.GetProperty("canBeCancelled").GetBoolean()));

        async Task<List<decimal>> Pending(bool isPending) =>
            [.. (await Json(await manager.GetAsync(Relative($"management/orders?search={code}&isRefundPending={isPending}")), HttpStatusCode.OK)).GetProperty("items").EnumerateArray()
                .Select(item => item.GetProperty("pendingRefund") is { ValueKind: JsonValueKind.Object } pending ? pending.GetProperty("amount").GetDecimal() : 0)];

        async Task<int> PendingCount() =>
            (await Json(await manager.GetAsync(Relative("management/orders/status-counts")), HttpStatusCode.OK)).EnumerateArray().Sum(item => item.GetProperty("refundPendingQuantity").GetInt32());

        CollectionAssert.AreEqual(new[] { 105m }, await Pending(true));
        Assert.AreEqual(0, (await Pending(false)).Count);
        var pendingBefore = await PendingCount();
        using var forbidden = await manager.PostAsJsonAsync(Relative($"management/orders/{code}/refunds"), new { Amount = 105, Reason = "x", RowVersion = 1 });
        Assert.AreEqual(HttpStatusCode.Forbidden, forbidden.StatusCode);
        order = await Refund(admin, 105, order, HttpStatusCode.OK);
        Assert.AreEqual("Refunded", order.GetProperty("status").GetString());
        CollectionAssert.AreEqual(new[] { 0m }, await Pending(false));
        Assert.AreEqual(pendingBefore - 1, await PendingCount());

        var seenByCustomer = await Order(client, code);
        Assert.AreEqual((210m, 0m), (seenByCustomer.GetProperty("refunded").GetProperty("amount").GetDecimal(), seenByCustomer.GetProperty("refundable").GetProperty("amount").GetDecimal()));
        Assert.IsFalse(seenByCustomer.GetRawText().Contains("Motivo interno", StringComparison.Ordinal));
        await using var scope = Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ComgasDbContext>();
        var renderer = scope.ServiceProvider.GetRequiredService<IEmailRenderer>();
        var email = (await Emails(context, EmailTemplateCode.OrderCancelled, code))[0];
        var text = renderer.Render(email.TemplateCode, "es", email.TemplateData).TextBody;
        StringAssert.Contains(text, "Se devolverán 105.00 USD");
        Assert.IsFalse(text.Contains("Motivo", StringComparison.Ordinal));
        var refunds = await Emails(context, EmailTemplateCode.OrderRefunded, code);
        Assert.AreEqual(2, refunds.Count);
        StringAssert.Contains(renderer.Render(refunds[0].TemplateCode, "es", refunds[0].TemplateData).TextBody, "Te devolvemos 105.00 USD");
    }

    [TestMethod]
    public async Task OrdersThatNobodyPaysInADayAreCancelledUnlessTheyAreBeingPaid()
    {
        using var client = await Factory.CreateCustomerClient();
        var contact = await ComgasApiFactory.NewContact(client);
        var forgotten = await PlaceOrder(client, contact);
        var paying = await PlaceOrder(client, contact);
        var recent = await PlaceOrder(client, contact);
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
        var code = await PlaceOrder(client, await ComgasApiFactory.NewContact(client));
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
        Assert.AreEqual(HttpStatusCode.OK, signed.StatusCode, await signed.Content.ReadAsStringAsync());
        Assert.AreEqual("Paid", (await Order(client, code)).GetProperty("status").GetString());
    }

    [TestMethod]
    public async Task WithoutAGatewayNothingCanBePaid()
    {
        await using var factory = new ComgasApiFactory();
        await using var closed = factory.WithWebHostBuilder(builder => builder.UseSetting("PaymentGateway:Provider", string.Empty));
        using var client = await Factory.CreateCustomerClient();
        var code = await PlaceOrder(client, await ComgasApiFactory.NewContact(client));
        var paymentId = await Start(client, code);

        await using var scope = closed.Services.CreateAsyncScope();
        Assert.IsFalse(scope.ServiceProvider.GetRequiredService<IPaymentGateway>().IsAvailable);
        await Assert.ThrowsExceptionAsync<Comgas.BuildingBlocks.Domain.Exceptions.NotFoundException>(() =>
            scope.ServiceProvider.GetRequiredService<FakePayments>().CompleteAsync(paymentId, true, CancellationToken.None));
    }

    [TestMethod]
    public async Task WithoutAGatewayOnlyTheTestAccountPaysAndItsOrdersDoNotCount()
    {
        await using var factory = new ComgasApiFactory();
        using var tester = await factory.CreateCustomerClient();
        var email = (await Json(await tester.GetAsync(Relative("accounts/me")), HttpStatusCode.OK)).GetProperty("email").GetString()!;
        await using var closed = factory.WithWebHostBuilder(builder => builder
            .UseSetting("PaymentGateway:Provider", string.Empty)
            .UseSetting("PaymentGateway:TestAccountEmail", email));
        using var client = await SignIn(closed, email);
        using var other = await factory.CreateCustomerClient();
        var otherEmail = (await Json(await other.GetAsync(Relative("accounts/me")), HttpStatusCode.OK)).GetProperty("email").GetString()!;
        using var stranger = await SignIn(closed, otherEmail);
        using var guest = closed.CreateClient(new() { BaseAddress = new Uri("https://localhost") });

        async Task<bool> CanPay(HttpClient user) =>
            (await Json(await user.GetAsync(Relative("purchase-options")), HttpStatusCode.OK)).GetProperty("isPaymentAvailable").GetBoolean();

        Assert.AreEqual((true, false, false), (await CanPay(client), await CanPay(stranger), await CanPay(guest)));

        var code = await PlaceOrder(client, await ComgasApiFactory.NewContact(client));
        Assert.IsTrue((await Order(client, code)).GetProperty("canRetryPayment").GetBoolean());
        var foreign = await PlaceOrder(stranger, await ComgasApiFactory.NewContact(stranger));
        using var refused = await stranger.PostAsync(Relative($"orders/{foreign}/payments"), null);
        Assert.AreEqual("PaymentNotAvailable", (await Json(refused, HttpStatusCode.Conflict)).GetProperty("code").GetString());

        // Ni siquiera sabiendo el pago lo aprueba otra cuenta.
        var paymentId = await Start(client, code);
        await Complete(stranger, paymentId, true, HttpStatusCode.NotFound);
        await Complete(client, paymentId, true, HttpStatusCode.NoContent);
        Assert.AreEqual("Paid", (await Order(client, code)).GetProperty("status").GetString());

        // En el panel sale marcado; la ficha también.
        using var manager = closed.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var signedIn = await manager.GetAsync(Relative("probe/sign-in/Manager"));
        var row = (await Json(await manager.GetAsync(Relative($"management/orders?search={code}")), HttpStatusCode.OK)).GetProperty("items").EnumerateArray().Single();
        Assert.IsTrue(row.GetProperty("isTest").GetBoolean());
        Assert.IsTrue((await Json(await manager.GetAsync(Relative($"management/orders/{code}")), HttpStatusCode.OK)).GetProperty("isTest").GetBoolean());
        Assert.IsFalse((await Json(await manager.GetAsync(Relative($"management/orders/{foreign}")), HttpStatusCode.OK)).GetProperty("isTest").GetBoolean());
    }

    private static async Task<HttpClient> SignIn(Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> factory, string email)
    {
        var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        await ComgasApiFactory.RefreshToken(client);
        using var session = await client.PostAsJsonAsync(Relative("sessions"), new { Email = email, Password = "una contraseña larga" });
        Assert.IsTrue(session.IsSuccessStatusCode, await session.Content.ReadAsStringAsync());
        await ComgasApiFactory.RefreshToken(client);
        return client;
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

    private static async Task<string> PlaceOrder(HttpClient client, Guid contact)
    {
        var order = TestOrdersApi.Order(contact, await TestOrdersApi.ProductId(client, "cilindro-nuevo-10kg"), 1);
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
