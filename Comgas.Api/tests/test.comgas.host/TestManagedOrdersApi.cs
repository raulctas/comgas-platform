using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Comgas.Application.Business.Emails;
using Comgas.Application.Business.Orders.Management;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.Domain.Emails;
using Comgas.Infrastructure.Persistence;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Comgas.Host.Tests;

/// <summary>Pedidos en el panel: el gestor los lista por estado y fecha y abre la ficha completa.</summary>
[TestClass]
public sealed class TestManagedOrdersApi
{
    private const string CrucesPoint = "0193e2c0-0003-7000-8000-000000000004";
    private static readonly ComgasApiFactory Factory = new();

    [ClassCleanup]
    public static void DisposeFactory() => Factory.Dispose();

    [TestMethod]
    public async Task AManagerListsTheOpenOrdersNewestFirstAndOpensTheFullDetail()
    {
        using var buyer = await Factory.CreateCustomerClient();
        var holder = $"Titular {Guid.CreateVersion7():N}";
        var number = await NewContract(buyer, holder);
        var cylinder = await ProductId(buyer, "cilindro-nuevo-10kg");
        var first = await Place(buyer, number, cylinder, 1);
        var second = await Place(buyer, number, cylinder, 1);

        using var manager = await SignedIn("Manager");
        var page = await Json(await manager.GetAsync(Relative($"management/orders?statuses=Placed&statuses=Paid&search={Uri.EscapeDataString(holder)}")), HttpStatusCode.OK);

        Assert.AreEqual(2, page.GetProperty("totalCount").GetInt32());
        Assert.AreEqual(1, page.GetProperty("totalPages").GetInt32());
        var items = page.GetProperty("items").EnumerateArray().ToList();
        CollectionAssert.AreEqual(new[] { second, first }, items.Select(item => item.GetProperty("reservationCode").GetString()).ToArray(), "Los más recientes primero.");
        var row = items[0];
        Assert.AreEqual("Placed", row.GetProperty("status").GetString());
        Assert.AreEqual(number, row.GetProperty("contractNumber").GetString());
        Assert.AreEqual("Family", row.GetProperty("segment").GetString());
        Assert.AreEqual(holder, row.GetProperty("holderFullName").GetString());
        Assert.AreEqual("1 × Cilindro nuevo con 10 kg de GLP", row.GetProperty("productsSummary").GetString());
        Assert.AreEqual(105m, row.GetProperty("total").GetProperty("amount").GetDecimal());
        Assert.IsFalse(row.GetProperty("isNotCollected").GetBoolean());
        Assert.IsFalse(string.IsNullOrEmpty(row.GetProperty("pickupPointName").GetString()));

        var detail = await Json(await manager.GetAsync(Relative($"management/orders/{first!.ToLowerInvariant()}")), HttpStatusCode.OK);
        Assert.AreEqual(first, detail.GetProperty("reservationCode").GetString());
        Assert.AreEqual("85010112345", detail.GetProperty("holder").GetProperty("nationalId").GetString());
        Assert.IsTrue(detail.GetProperty("fullPickupPerson").GetProperty("isHolder").GetBoolean());
        Assert.AreEqual("85010112345", detail.GetProperty("fullPickupPerson").GetProperty("nationalId").GetString());
        Assert.AreEqual(holder, detail.GetProperty("fullPickupPerson").GetProperty("fullName").GetString());
        Assert.AreEqual("*******2345", detail.GetProperty("pickupPerson").GetProperty("nationalIdMasked").GetString());
        Assert.AreEqual("Calle 1 # 23", detail.GetProperty("holder").GetProperty("address").GetString());
        Assert.AreEqual("ana@example.com", detail.GetProperty("fullPayer").GetProperty("email").GetString());
        Assert.AreEqual(1, detail.GetProperty("lines").GetArrayLength());
        Assert.IsTrue(detail.GetProperty("timeline").GetArrayLength() >= 1);
        Assert.AreEqual(CrucesPoint, detail.GetProperty("pickupPoint").GetProperty("pickupPointId").GetString());
    }

    [TestMethod]
    public async Task OrdersCanBeSearchedByCodeOrContractSortedAndFilteredByStatus()
    {
        using var buyer = await Factory.CreateCustomerClient();
        var number = await NewContract(buyer, $"Titular {Guid.CreateVersion7():N}");
        var cylinder = await ProductId(buyer, "cilindro-nuevo-10kg");
        var first = await Place(buyer, number, cylinder, 1);
        var second = await Place(buyer, number, cylinder, 2);
        using var admin = await SignedIn("Administrator");

        async Task<string?[]> Codes(string query) =>
            [.. (await Json(await admin.GetAsync(Relative($"management/orders?{query}")), HttpStatusCode.OK))
                .GetProperty("items").EnumerateArray().Select(item => item.GetProperty("reservationCode").GetString())];

        CollectionAssert.AreEqual(new[] { first }, await Codes($"search=%20{first}%20"));
        CollectionAssert.AreEqual(new[] { first, second }, await Codes($"search={number}&sortDirection=Asc"));
        CollectionAssert.AreEqual(new[] { second, first }, await Codes($"search={number}&sortBy=PaidAt"));
        CollectionAssert.AreEqual(new[] { first, second }, await Codes($"search={number}&sortBy=PaidAt&sortDirection=Asc"));
        CollectionAssert.AreEqual(new[] { second }, await Codes($"search={number}&pageSize=1"));
        Assert.AreEqual(0, (await Codes($"search={number}&statuses=Delivered&statuses=Cancelled&statuses=Refunded")).Length, "Sin pedidos en el historial.");
        Assert.IsTrue((await Codes("search=%20&pageSize=100")).Length >= 2, "Una búsqueda vacía no filtra.");
    }

    [TestMethod]
    public async Task TheSummaryCountsOrdersByStatusAndTheListFindsTheOnesNotCollected()
    {
        // Con su propia base de datos: los demás tests crean pedidos a la vez.
        var database = HostDatabase.For("comgas_host_samples");
        await HostAssembly.PrepareDatabase(database);
        await using var factory = new ComgasApiFactory(database);
        using var manager = await SignedIn("Manager", factory);

        async Task<Dictionary<string, (int Orders, int NotCollected, int Delayed)>> Counts() =>
            (await Json(await manager.GetAsync(Relative("management/orders/status-counts")), HttpStatusCode.OK)).EnumerateArray().ToDictionary(
                item => item.GetProperty("status").GetString()!,
                item => (item.GetProperty("ordersQuantity").GetInt32(), item.GetProperty("notCollectedQuantity").GetInt32(), item.GetProperty("delayedQuantity").GetInt32()));

        async Task<List<bool>> Found(bool isNotCollected) =>
            [.. (await Json(await manager.GetAsync(Relative($"management/orders?statuses=ReadyForPickup&isNotCollected={isNotCollected}")), HttpStatusCode.OK))
                .GetProperty("items").EnumerateArray().Select(item => item.GetProperty("isNotCollected").GetBoolean())];

        Assert.AreEqual(0, (await Counts()).Count);
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SampleOrders>().CreateAsync(null, CancellationToken.None);

        var counts = await Counts();
        Assert.AreEqual(8, counts.Count);
        Assert.AreEqual((2, 0, 0), counts["Placed"]);
        Assert.AreEqual((2, 0, 1), counts["Paid"]);
        Assert.AreEqual((2, 0, 1), counts["InWarehouse"]);
        Assert.AreEqual((5, 2, 0), counts["ReadyForPickup"]);
        Assert.AreEqual((1, 0, 0), counts["Incident"]);
        CollectionAssert.AreEqual(new[] { true, true }, await Found(true));
        CollectionAssert.AreEqual(new[] { false, false, false }, await Found(false));

        async Task<List<JsonElement>> Items(string query) =>
            [.. (await Json(await manager.GetAsync(Relative($"management/orders?{query}")), HttpStatusCode.OK)).GetProperty("items").EnumerateArray()];

        var delayed = await Items("isDelayed=true");
        CollectionAssert.AreEquivalent(new[] { "Paid", "InWarehouse" }, delayed.Select(item => item.GetProperty("status").GetString()).ToArray());
        Assert.IsTrue(delayed.All(item => item.GetProperty("isDelayed").GetBoolean() && item.GetProperty("statusSince").GetDateTime() < DateTime.UtcNow.AddHours(-48)));
        var others = await Items("isDelayed=false&pageSize=50");
        Assert.AreEqual(14, others.Count);
        Assert.IsFalse(others.Any(item => item.GetProperty("isDelayed").GetBoolean()));
        var called = others.Where(item => item.GetProperty("lastContact").ValueKind != JsonValueKind.Null).ToList();
        Assert.AreEqual("NoAnswer", called.Single().GetProperty("lastContact").GetProperty("result").GetString());

        // Los puntos con pedidos, y cada pedido en el filtro del suyo.
        var points = (await Json(await manager.GetAsync(Relative("management/orders/pickup-points")), HttpStatusCode.OK)).EnumerateArray().ToList();
        Assert.IsTrue(points.Count > 1);
        var inPoints = 0;
        foreach (var point in points)
        {
            var found = await Items($"pickupPointId={point.GetProperty("pickupPointId").GetGuid()}&pageSize=50");
            Assert.IsTrue(found.Count > 0 && found.All(item => item.GetProperty("pickupPointName").GetString() == point.GetProperty("name").GetString()));
            inPoints += found.Count;
        }

        Assert.AreEqual(16, inPoints);

        // Lo que hace el worker: marca el que lleva más de 72 horas listo, y al repetirlo no queda ninguno.
        var sender = scope.ServiceProvider.GetRequiredService<ICommandSender>();
        Assert.AreEqual(1, (await sender.Send(new MarkUncollectedOrdersCommand(), CancellationToken.None)).Marked);
        Assert.AreEqual(0, (await sender.Send(new MarkUncollectedOrdersCommand(), CancellationToken.None)).Marked);
        Assert.AreEqual((5, 3, 0), (await Counts())["ReadyForPickup"]);
        var reminders = await Emails(scope.ServiceProvider);
        Assert.AreEqual(2, reminders.Count, "Un aviso a quien paga y otro al titular.");
        Assert.IsTrue(reminders.All(email => email.Subject.Contains("te espera en", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task AManagerChangesTheStatusAndTheOrderKeepsWhoDidItAndWhy()
    {
        var database = HostDatabase.For("comgas_host_status_changes");
        await HostAssembly.PrepareDatabase(database);
        await using var factory = new ComgasApiFactory(database);
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SampleOrders>().CreateAsync(null, CancellationToken.None);
        using var manager = await SignedIn("Manager", factory);
        await ComgasApiFactory.RefreshToken(manager);
        var page = await Json(await manager.GetAsync(Relative("management/orders?statuses=Paid")), HttpStatusCode.OK);
        var code = page.GetProperty("items")[0].GetProperty("reservationCode").GetString();

        CollectionAssert.AreEqual(new[] { "InWarehouse", "Incident" }, page.GetProperty("items")[0].GetProperty("allowedStatuses").EnumerateArray().Select(item => item.GetString()).ToArray(), "También en el listado.");

        async Task<JsonElement> Change(object form, HttpStatusCode expected, string? reservationCode = null) =>
            await Json(await manager.PostAsJsonAsync(Relative($"management/orders/{reservationCode ?? code}/status-changes"), form), expected);

        var order = await Json(await manager.GetAsync(Relative($"management/orders/{code}")), HttpStatusCode.OK);
        CollectionAssert.AreEqual(new[] { "InWarehouse", "Incident" }, order.GetProperty("allowedStatuses").EnumerateArray().Select(item => item.GetString()).ToArray());
        var version = order.GetProperty("rowVersion").GetInt32();

        var moved = await Change(new { TargetStatus = "InWarehouse", RowVersion = version }, HttpStatusCode.OK);
        Assert.AreEqual("InWarehouse", moved.GetProperty("status").GetString());
        Assert.AreEqual(version + 1, moved.GetProperty("rowVersion").GetInt32());

        var stale = await Change(new { TargetStatus = "ReadyForPickup", RowVersion = version }, HttpStatusCode.Conflict);
        Assert.AreEqual("ConcurrentUpdate", stale.GetProperty("code").GetString());
        var skipped = await Change(new { TargetStatus = "Delivered", RowVersion = version + 1 }, HttpStatusCode.Conflict);
        Assert.AreEqual("OrderInvalidStatusTransition", skipped.GetProperty("code").GetString());
        var unexplained = await Change(new { TargetStatus = "Incident", RowVersion = version + 1 }, HttpStatusCode.BadRequest);
        Assert.AreEqual("NoteRequired", unexplained.GetProperty("code").GetString());
        var empty = await Change(new { }, HttpStatusCode.BadRequest);
        Assert.AreEqual("Validation", empty.GetProperty("code").GetString());
        await Change(new { TargetStatus = "InWarehouse", RowVersion = 0 }, HttpStatusCode.NotFound, "ZZZZZZZZZZ");
        await Change(new { TargetStatus = "InWarehouse", RowVersion = 0 }, HttpStatusCode.NotFound, "no-es-un-codigo");

        await Change(new { TargetStatus = "Incident", Note = "Cilindro golpeado", RowVersion = version + 1 }, HttpStatusCode.OK);
        var saved = await Json(await manager.GetAsync(Relative($"management/orders/{code}")), HttpStatusCode.OK);
        Assert.AreEqual("Incident", saved.GetProperty("status").GetString());
        var last = saved.GetProperty("timeline").EnumerateArray().Last();
        Assert.AreEqual("Cilindro golpeado", last.GetProperty("note").GetString());
        Assert.AreEqual("Probe", last.GetProperty("createdByName").GetString());

        // Un correo por cambio a quien paga y otro al titular; los intentos rechazados no avisan y el motivo no sale.
        var emails = await Emails(scope.ServiceProvider);
        CollectionAssert.AreEquivalent(
            new[] { $"Estamos preparando tu pedido {code}", $"Estamos preparando tu pedido {code}", $"Hay un problema con tu pedido {code}", $"Hay un problema con tu pedido {code}" },
            emails.Select(email => email.Subject).ToArray());
        Assert.IsFalse(emails.Any(email => email.TextBody.Contains("golpeado", StringComparison.Ordinal)));
    }

    /// <summary>Los correos de pedidos en cola, ya redactados: si a una plantilla le faltara un dato, fallaría aquí.</summary>
    private static async Task<List<RenderedEmail>> Emails(IServiceProvider services)
    {
        var renderer = services.GetRequiredService<IEmailRenderer>();
        var queued = await services.GetRequiredService<ComgasDbContext>().Set<OutboxEmail>().AsNoTracking()
            .Where(email => email.TemplateCode.StartsWith("order.")).ToListAsync();
        return [.. queued.Select(email => renderer.Render(email.TemplateCode, email.LanguageCode, email.TemplateData))];
    }

    [TestMethod]
    public async Task AManagerAddsInternalNotesWithoutChangingTheOrder()
    {
        var database = HostDatabase.For("comgas_host_notes");
        await HostAssembly.PrepareDatabase(database);
        await using var factory = new ComgasApiFactory(database);
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SampleOrders>().CreateAsync(null, CancellationToken.None);
        using var manager = await SignedIn("Manager", factory);
        await ComgasApiFactory.RefreshToken(manager);
        var page = await Json(await manager.GetAsync(Relative("management/orders?statuses=Placed")), HttpStatusCode.OK);
        var summary = page.GetProperty("items")[0];
        var code = summary.GetProperty("reservationCode").GetString();

        async Task<JsonElement> Add(object form, HttpStatusCode expected, string? reservationCode = null) =>
            await Json(await manager.PostAsJsonAsync(Relative($"management/orders/{reservationCode ?? code}/notes"), form), expected);

        await Add(new { Note = "Llamé y no contesta" }, HttpStatusCode.OK);
        Assert.AreEqual("Validation", (await Add(new { Note = " " }, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        Assert.AreEqual("Validation", (await Add(new { Note = new string('a', 501) }, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        await Add(new { Note = "Nota" }, HttpStatusCode.NotFound, "ZZZZZZZZZZ");
        await Add(new { Note = "Nota" }, HttpStatusCode.NotFound, "no-es-un-codigo");

        var saved = await Json(await manager.GetAsync(Relative($"management/orders/{code}")), HttpStatusCode.OK);
        var last = saved.GetProperty("timeline").EnumerateArray().Last();
        Assert.AreEqual("Note", last.GetProperty("type").GetString());
        Assert.AreEqual("Llamé y no contesta", last.GetProperty("note").GetString());
        Assert.AreEqual("Probe", last.GetProperty("createdByName").GetString());
        Assert.AreEqual("Placed", saved.GetProperty("status").GetString());
        Assert.AreEqual(summary.GetProperty("rowVersion").GetInt32(), saved.GetProperty("rowVersion").GetInt32(), "Una nota no invalida la ficha que otra persona tiene abierta.");
    }

    [TestMethod]
    public async Task AManagerRegistersContactAttemptsWithoutChangingTheOrder()
    {
        var database = HostDatabase.For("comgas_host_contacts");
        await HostAssembly.PrepareDatabase(database);
        await using var factory = new ComgasApiFactory(database);
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SampleOrders>().CreateAsync(null, CancellationToken.None);
        using var manager = await SignedIn("Manager", factory);
        await ComgasApiFactory.RefreshToken(manager);
        var before = (await Json(await manager.GetAsync(Relative("management/orders?statuses=Paid&isDelayed=true")), HttpStatusCode.OK)).GetProperty("items")[0];
        var code = before.GetProperty("reservationCode").GetString();

        async Task<JsonElement> Add(object form, HttpStatusCode expected, string? reservationCode = null) =>
            await Json(await manager.PostAsJsonAsync(Relative($"management/orders/{reservationCode ?? code}/contact-attempts"), form), expected);

        await Add(new { Channel = "Phone", Result = "NoAnswer" }, HttpStatusCode.OK);
        await Task.Delay(20);
        var saved = await Add(new { Channel = "WhatsApp", Result = "WillCollect", Note = "Viene mañana" }, HttpStatusCode.OK);
        Assert.AreEqual("Validation", (await Add(new { Channel = "Phone" }, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        Assert.AreEqual("Validation", (await Add(new { Channel = "Phone", Result = "NoAnswer", Note = new string('a', 501) }, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        await Add(new { Channel = "Phone", Result = "NoAnswer" }, HttpStatusCode.NotFound, "ZZZZZZZZZZ");
        await Add(new { Channel = "Phone", Result = "NoAnswer" }, HttpStatusCode.NotFound, "no-es-un-codigo");

        var attempts = saved.GetProperty("contactAttempts").EnumerateArray().ToList();
        Assert.AreEqual(2, attempts.Count);
        Assert.AreEqual("Phone", attempts[0].GetProperty("channel").GetString());
        Assert.AreEqual("WillCollect", attempts[1].GetProperty("result").GetString());
        Assert.AreEqual("Viene mañana", attempts[1].GetProperty("note").GetString());
        Assert.AreEqual("Probe", attempts[1].GetProperty("createdByName").GetString());
        Assert.IsTrue(saved.GetProperty("isDelayed").GetBoolean(), "Llamar no lo saca de los atascados.");
        Assert.AreEqual("Paid", saved.GetProperty("status").GetString());
        Assert.AreEqual(before.GetProperty("rowVersion").GetInt32(), saved.GetProperty("rowVersion").GetInt32());
        var row = (await Json(await manager.GetAsync(Relative($"management/orders?search={code}")), HttpStatusCode.OK)).GetProperty("items")[0];
        Assert.AreEqual("WillCollect", row.GetProperty("lastContact").GetProperty("result").GetString(), "En la lista, el último.");
    }

    [TestMethod]
    public async Task OnlyManagementSessionsMaySeeOrders()
    {
        using var anonymous = Factory.CreateHttpsClient();
        using var customer = await SignedIn("Customer");
        using var manager = await SignedIn("Manager");

        using var withoutSession = await anonymous.GetAsync(Relative("management/orders"));
        using var asCustomer = await customer.GetAsync(Relative("management/orders"));
        using var countsAsCustomer = await customer.GetAsync(Relative("management/orders/status-counts"));
        await ComgasApiFactory.RefreshToken(customer);
        using var changeAsCustomer = await customer.PostAsJsonAsync(Relative("management/orders/ABCDEFGHJK/status-changes"), new { TargetStatus = "InWarehouse", RowVersion = 0 });
        using var noteAsCustomer = await customer.PostAsJsonAsync(Relative("management/orders/ABCDEFGHJK/notes"), new { Note = "Nota" });
        using var contactAsCustomer = await customer.PostAsJsonAsync(Relative("management/orders/ABCDEFGHJK/contact-attempts"), new { Channel = "Phone", Result = "NoAnswer" });
        using var detailAsCustomer = await customer.GetAsync(Relative("management/orders/ABCDEFGHJK"));
        using var unknown = await manager.GetAsync(Relative("management/orders/ABCDEFGHJK"));
        using var malformed = await manager.GetAsync(Relative("management/orders/no-es-un-codigo"));
        using var tooBig = await manager.GetAsync(Relative("management/orders?pageSize=101"));

        Assert.AreEqual(HttpStatusCode.Unauthorized, withoutSession.StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, asCustomer.StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, countsAsCustomer.StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, changeAsCustomer.StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, noteAsCustomer.StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, contactAsCustomer.StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, detailAsCustomer.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, malformed.StatusCode);
        Assert.AreEqual("Validation", (await Json(tooBig, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
    }

    private static Uri Relative(string path) => new(path, UriKind.Relative);

    private static async Task<string?> Place(HttpClient client, string contractNumber, Guid productId, int quantity)
    {
        var form = new
        {
            ContractNumber = contractNumber,
            PickupPointId = Guid.Parse(CrucesPoint),
            Lines = new[] { new { ProductId = productId, ItemsQuantity = quantity } },
            Payer = new { FullName = "Ana Payer", Email = "ana@example.com", Phone = (string?)null, CountryId = "ES" },
            LanguageCode = "es",
            AcceptsTerms = true,
            IdempotencyKey = Guid.CreateVersion7(),
        };
        var placed = await Json(await client.PostAsJsonAsync(Relative("orders"), form), HttpStatusCode.Created);
        await Task.Delay(20);
        return placed.GetProperty("reservationCode").GetString();
    }

    private static async Task<string> NewContract(HttpClient client, string holder)
    {
        var form = new
        {
            Segment = "Family",
            HolderFullName = holder,
            NationalId = "85010112345",
            Phone = "+53 5 123 4567",
            Email = "maria@example.com",
            MunicipalityId = CubaDivision.MunicipalityId(6, 4),
            Address = "Calle 1 # 23",
            LanguageCode = "es",
            AcceptsTerms = true,
            AcceptsPrivacy = true,
            IdempotencyKey = Guid.CreateVersion7(),
        };
        var created = await Json(await client.PostAsJsonAsync(Relative("contracts"), form), HttpStatusCode.Created);
        return created.GetProperty("contractNumber").GetString()!;
    }

    private static async Task<Guid> ProductId(HttpClient client, string slug)
    {
        var products = await Json(await client.GetAsync(Relative("products")), HttpStatusCode.OK);
        return products.EnumerateArray().Single(product => product.GetProperty("slug").GetString() == slug).GetProperty("productId").GetGuid();
    }

    private static async Task<HttpClient> SignedIn(string role, ComgasApiFactory? factory = null)
    {
        var client = (factory ?? Factory).CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = true });
        using var signIn = await client.GetAsync(Relative($"probe/sign-in/{role}"));
        return client;
    }

    private static async Task<HttpClient> WithToken()
    {
        var client = Factory.CreateHttpsClient();
        using var token = await client.GetAsync(Relative("antiforgery-token"));
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", JsonDocument.Parse(await token.Content.ReadAsStringAsync()).RootElement.GetProperty("token").GetString());
        return client;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response, HttpStatusCode expected)
    {
        using (response)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.AreEqual(expected, response.StatusCode, body);
            return JsonDocument.Parse(body).RootElement.Clone();
        }
    }
}
