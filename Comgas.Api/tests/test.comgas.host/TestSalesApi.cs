using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Comgas.Application.Business.Orders.Management;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.Domain.Orders;
using Comgas.Infrastructure.Persistence;
using Comgas.Infrastructure.Persistence.Development;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Comgas.Host.Tests;

/// <summary>Cupos y ventas de la dirección, y lo que ve cada gestor. Cada prueba con su base de datos: cambian cupos y cuentan ventas.</summary>
[TestClass]
public sealed class TestSalesApi
{
    private const string Cruces = "0193e2c0-0003-7000-8000-000000000004";

    [TestMethod]
    public async Task TheDirectorSetsWhatIsLeftToSellAndEveryPurchaseTakesItsUnits()
    {
        await using var factory = await NewFactory("comgas_host_quotas");
        using var director = await SignedIn(factory, "AdministrativeDirector");
        using var client = await factory.CreateCustomerClient();
        var contact = await ComgasApiFactory.NewContact(client);
        var cylinder = await TestOrdersApi.ProductId(client, "cilindro-nuevo-10kg");
        var path = Relative($"management/sales-quotas/{Cruces}/{cylinder}");

        async Task<JsonElement> Quota() =>
            (await Json(await director.GetAsync(Relative("management/sales-quotas")), HttpStatusCode.OK)).EnumerateArray()
                .Single(item => item.GetProperty("pickupPointId").GetString() == Cruces && item.GetProperty("productId").GetGuid() == cylinder);
        async Task<HttpResponseMessage> Set(int quantity, int? rowVersion) => await director.PutAsJsonAsync(path, new { AvailableQuantity = quantity, RowVersion = rowVersion });
        async Task<bool> IsSoldOut() =>
            (await Json(await client.GetAsync(Relative("pickup-points")), HttpStatusCode.OK)).EnumerateArray()
                .Single(item => item.GetProperty("pickupPointId").GetString() == Cruces).GetProperty("soldOutProductIds").EnumerateArray().Any(item => item.GetGuid() == cylinder);
        async Task<int?> LastItems() =>
            (await Json(await client.GetAsync(Relative("pickup-points")), HttpStatusCode.OK)).EnumerateArray()
                .Single(item => item.GetProperty("pickupPointId").GetString() == Cruces).GetProperty("lastItems").EnumerateArray()
                .Where(item => item.GetProperty("productId").GetGuid() == cylinder).Select(item => (int?)item.GetProperty("itemsQuantity").GetInt32()).SingleOrDefault();
        async Task<HttpResponseMessage> Buy(int quantity) => await client.PostAsJsonAsync(Relative("orders"), TestOrdersApi.Order(contact, cylinder, quantity));

        var before = await Quota();
        Assert.AreEqual((DevelopmentSalesQuotas.Quantity, 0, 0), Quantities(before));
        Assert.IsFalse(await IsSoldOut());
        Assert.IsNull(await LastItems(), "Si quedan de sobra, no se dice cuántas.");
        Assert.AreEqual(HttpStatusCode.NoContent, (await Set(3, Version(before))).StatusCode);
        Assert.AreEqual("ConcurrentUpdate", (await Json(await Set(9, Version(before)), HttpStatusCode.Conflict)).GetProperty("code").GetString());
        Assert.AreEqual(HttpStatusCode.BadRequest, (await Set(-1, 0)).StatusCode);
        Assert.AreEqual(HttpStatusCode.NoContent, (await Set(3, Version(await Quota()))).StatusCode, "Sin cambios no apunta nada.");

        var first = (await Json(await Buy(2), HttpStatusCode.Created)).GetProperty("reservationCode").GetString()!;
        Assert.AreEqual((1, 2, 0), Quantities(await Quota()));
        Assert.AreEqual(1, await LastItems());
        var soldOut = await Json(await Buy(2), HttpStatusCode.Conflict);
        Assert.AreEqual("ProductSoldOut", soldOut.GetProperty("code").GetString());
        Assert.AreEqual((1, 2, 0), Quantities(await Quota()), "Un pedido rechazado no descuenta ni queda guardado.");

        // La última unidad, para uno solo.
        var last = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Buy(1)));
        CollectionAssert.AreEquivalent(
            new[] { HttpStatusCode.Created, HttpStatusCode.Conflict, HttpStatusCode.Conflict, HttpStatusCode.Conflict },
            last.Select(response => response.StatusCode).ToArray());
        Assert.AreEqual((0, 3, 0), Quantities(await Quota()));
        Assert.IsTrue(await IsSoldOut());
        Assert.IsNull(await LastItems());

        // Uno que nadie paga vuelve al cupo; los que ya no están en venta, no.
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ComgasDbContext>();
        var expired = ReservationCode.Parse(first);
        await context.Set<Order>().Where(order => order.ReservationCode == expired).ExecuteUpdateAsync(change => change.SetProperty(order => order.CreatedAt, DateTime.UtcNow.AddHours(-25)));
        await scope.ServiceProvider.GetRequiredService<ICommandSender>().Send(new Comgas.Application.Business.Orders.ExpireUnpaidOrdersCommand(), CancellationToken.None);
        Assert.AreEqual((2, 1, 0), Quantities(await Quota()));

        // Pagado cuenta como vendido; cancelado por el equipo, vuelve.
        var paid = (await Json(await Buy(1), HttpStatusCode.Created)).GetProperty("reservationCode").GetString()!;
        await Pay(client, paid);
        Assert.AreEqual((1, 1, 1), Quantities(await Quota()));
        using var admin = await SignedIn(factory, "Administrator");
        var order = await Json(await admin.GetAsync(Relative($"management/orders/{paid}")), HttpStatusCode.OK);
        await Json(await admin.PostAsJsonAsync(Relative($"management/orders/{paid}/cancellations"), new { Reason = "Error nuestro", RowVersion = Version(order) }), HttpStatusCode.OK);
        Assert.AreEqual((2, 1, 0), Quantities(await Quota()));

        // Un pedido anterior a los cupos no los devuelve.
        var old = (await Json(await Buy(1), HttpStatusCode.Created)).GetProperty("reservationCode").GetString()!;
        var oldCode = ReservationCode.Parse(old);
        await context.Set<Order>().Where(item => item.ReservationCode == oldCode).ExecuteUpdateAsync(change => change.SetProperty(item => item.HoldsQuota, false));
        await Pay(client, old);
        order = await Json(await admin.GetAsync(Relative($"management/orders/{old}")), HttpStatusCode.OK);
        await Json(await admin.PostAsJsonAsync(Relative($"management/orders/{old}/cancellations"), new { Reason = "Error nuestro", RowVersion = Version(order) }), HttpStatusCode.OK);
        Assert.AreEqual(1, Quantities(await Quota()).Available);

        var changes = (await Json(await admin.GetAsync(Relative("management/sales-quotas/changes")), HttpStatusCode.OK)).EnumerateArray().ToList();
        Assert.AreEqual((DevelopmentSalesQuotas.Quantity, 3), (changes[0].GetProperty("quantityFrom").GetInt32(), changes[0].GetProperty("quantityTo").GetInt32()));
        Assert.AreEqual("Probe", changes[0].GetProperty("authorName").GetString());
        Assert.AreEqual(JsonValueKind.Null, changes[^1].GetProperty("quantityFrom").ValueKind);
    }

    [TestMethod]
    public async Task ASoldOutProductSaysWhenItIsBackUntilThatDayOrUntilThereAreUnits()
    {
        await using var factory = await NewFactory("comgas_host_back_on_sale");
        using var director = await SignedIn(factory, "AdministrativeDirector");
        using var client = await factory.CreateCustomerClient();
        var cylinder = await TestOrdersApi.ProductId(client, "cilindro-nuevo-10kg");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var date = today.AddDays(10);
        var text = date.ToString("O", CultureInfo.InvariantCulture);

        async Task<JsonElement> Quota() =>
            (await Json(await director.GetAsync(Relative("management/sales-quotas")), HttpStatusCode.OK)).EnumerateArray()
                .Single(item => item.GetProperty("pickupPointId").GetString() == Cruces && item.GetProperty("productId").GetGuid() == cylinder);
        async Task<HttpResponseMessage> Set(int quantity, DateOnly? backOnSaleOn) =>
            await director.PutAsJsonAsync(Relative($"management/sales-quotas/{Cruces}/{cylinder}"), new { AvailableQuantity = quantity, BackOnSaleOn = backOnSaleOn, RowVersion = Version(await Quota()) });
        async Task<string?> Announced() =>
            (await Json(await client.GetAsync(Relative("pickup-points")), HttpStatusCode.OK)).EnumerateArray()
                .Single(item => item.GetProperty("pickupPointId").GetString() == Cruces).GetProperty("backOnSaleDates").EnumerateArray()
                .Where(item => item.GetProperty("productId").GetGuid() == cylinder).Select(item => item.GetProperty("backOnSaleOn").GetString()).SingleOrDefault();

        foreach (var wrong in new[] { today.AddDays(-3), today.AddDays(400) })
        {
            Assert.AreEqual("InvalidBackOnSaleDate", (await Json(await Set(0, wrong), HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        }

        Assert.AreEqual(HttpStatusCode.NoContent, (await Set(0, null)).StatusCode);
        Assert.IsNull(await Announced());
        Assert.AreEqual(HttpStatusCode.NoContent, (await Set(0, date)).StatusCode);
        Assert.AreEqual(text, await Announced());
        Assert.AreEqual(text, (await Quota()).GetProperty("backOnSaleOn").GetString());
        var change = (await Json(await director.GetAsync(Relative("management/sales-quotas/changes")), HttpStatusCode.OK)).EnumerateArray().First();
        Assert.AreEqual(text, change.GetProperty("backOnSaleOn").GetString());

        // Al pasar el día no se promete nada, y la venta no se abre sola.
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ComgasDbContext>().Set<Comgas.Domain.Sales.SalesQuota>().Where(quota => quota.BackOnSaleOn != null)
            .ExecuteUpdateAsync(quota => quota.SetProperty(item => item.BackOnSaleOn, today.AddDays(-3)));
        Assert.IsNull(await Announced());
        var expired = await Quota();
        Assert.AreEqual((JsonValueKind.Null, 0), (expired.GetProperty("backOnSaleOn").ValueKind, expired.GetProperty("availableQuantity").GetInt32()));

        Assert.AreEqual(HttpStatusCode.NoContent, (await Set(5, date)).StatusCode);
        Assert.IsNull(await Announced());
    }

    [TestMethod]
    public async Task WithoutAQuotaAProductIsNotSoldAndOnlyWhatThePointOffersHasOne()
    {
        await using var factory = await NewFactory("comgas_host_no_quotas");
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ComgasDbContext>();
        await context.Set<Comgas.Domain.Sales.SalesQuotaChange>().IgnoreQueryFilters().ExecuteDeleteAsync();
        await context.Set<Comgas.Domain.Sales.SalesQuota>().IgnoreQueryFilters().ExecuteDeleteAsync();
        using var client = await factory.CreateCustomerClient();
        using var director = await SignedIn(factory, "AdministrativeDirector");
        var cylinder = await TestOrdersApi.ProductId(client, "cilindro-nuevo-10kg");
        var contact = await ComgasApiFactory.NewContact(client);

        var quota = (await Json(await director.GetAsync(Relative("management/sales-quotas")), HttpStatusCode.OK)).EnumerateArray().First();
        Assert.AreEqual(JsonValueKind.Null, quota.GetProperty("availableQuantity").ValueKind);
        Assert.AreEqual("ProductSoldOut", (await Json(await client.PostAsJsonAsync(Relative("orders"), TestOrdersApi.Order(contact, cylinder, 1)), HttpStatusCode.Conflict)).GetProperty("code").GetString());
        Assert.AreEqual(HttpStatusCode.NoContent, (await director.PutAsJsonAsync(Relative($"management/sales-quotas/{Cruces}/{cylinder}"), new { AvailableQuantity = 1 })).StatusCode);
        Assert.AreEqual(HttpStatusCode.Created, (await client.PostAsJsonAsync(Relative("orders"), TestOrdersApi.Order(contact, cylinder, 1))).StatusCode);

        await context.Set<Comgas.Domain.PickupPoints.PickupPointProduct>().Where(item => item.PickupPointId == Guid.Parse(Cruces) && item.ProductId == cylinder).ExecuteDeleteAsync();
        var notOffered = await director.PutAsJsonAsync(Relative($"management/sales-quotas/{Cruces}/{cylinder}"), new { AvailableQuantity = 1 });
        Assert.AreEqual("ProductNotAvailableAtPickupPoint", (await Json(notOffered, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
    }

    [TestMethod]
    public async Task SalesAddUpByPointAndTheDirectorOnlyReadsOrders()
    {
        await using var factory = await NewFactory("comgas_host_sales");
        using var director = await SignedIn(factory, "AdministrativeDirector");
        using var manager = await SignedIn(factory, "Manager", Cruces);
        using var client = await factory.CreateCustomerClient();
        var contact = await ComgasApiFactory.NewContact(client);
        var cylinder = await TestOrdersApi.ProductId(client, "cilindro-nuevo-10kg");
        async Task<List<JsonElement>> Sales(string query = "") => [.. (await Json(await director.GetAsync(Relative($"management/sales{query}")), HttpStatusCode.OK)).EnumerateArray()];

        Assert.AreEqual(0, (await Sales()).Count);
        var code = (await Json(await client.PostAsJsonAsync(Relative("orders"), TestOrdersApi.Order(contact, cylinder, 2)), HttpStatusCode.Created)).GetProperty("reservationCode").GetString()!;
        Assert.AreEqual(0, (await Sales()).Count, "Sin pagar no es una venta.");
        await Pay(client, code);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "America/Havana"));
        string Between(int from, int to) => string.Create(CultureInfo.InvariantCulture, $"?from={today.AddDays(from):O}&to={today.AddDays(to):O}");
        Assert.AreEqual(0, (await Sales(Between(-7, -1))).Count, "Hasta ayer, incluido.");
        var point = (await Sales(Between(0, 0))).Single();
        Assert.AreEqual((Cruces, 1, 210m), (point.GetProperty("pickupPointId").GetString(), point.GetProperty("ordersQuantity").GetInt32(), point.GetProperty("amount").GetProperty("amount").GetDecimal()));
        Assert.AreEqual(2, point.GetProperty("products").EnumerateArray().Single().GetProperty("quantity").GetInt32());

        async Task<(int Orders, int Units, decimal Amount, int Products)> Statistics(string query)
        {
            var statistics = await Json(await director.GetAsync(Relative($"management/sales/statistics{query}")), HttpStatusCode.OK);
            var total = statistics.GetProperty("total");
            return (total.GetProperty("ordersQuantity").GetInt32(), total.GetProperty("unitsQuantity").GetInt32(), total.GetProperty("amount").GetProperty("amount").GetDecimal(), statistics.GetProperty("products").GetArrayLength());
        }

        Assert.AreEqual((1, 2, 210m, 1), await Statistics(Between(-83, 0)));
        Assert.AreEqual((1, 2, 210m, 1), await Statistics($"{Between(0, 0)}&pickupPointId={Cruces}"));
        Assert.AreEqual((0, 0, 0m, 0), await Statistics($"{Between(-400, 0)}&pickupPointId={Guid.NewGuid()}"));
        foreach (var wrong in new[] { "management/sales/statistics", $"management/sales/statistics{Between(0, -1)}", $"management/sales{Between(0, -1)}" })
        {
            Assert.AreEqual(HttpStatusCode.BadRequest, (await director.GetAsync(Relative(wrong))).StatusCode, wrong);
        }

        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ComgasDbContext>();
        await context.Set<Order>().ExecuteUpdateAsync(change => change.SetProperty(order => order.PaidAt, DateTime.UtcNow.AddDays(-8)));
        Assert.AreEqual(0, (await Sales(Between(-6, 0))).Count);
        Assert.AreEqual(1, (await Sales()).Count);
        await context.Set<Order>().ExecuteUpdateAsync(change => change.SetProperty(order => order.IsTest, true));
        Assert.AreEqual(1, (await Sales()).Count, "Los pedidos de prueba cuentan como los demás.");

        // La dirección ve los pedidos de todos los puntos, pero no cambia ninguno.
        Assert.AreEqual(1, (await Json(await director.GetAsync(Relative($"management/orders?pickupPointId={Cruces}")), HttpStatusCode.OK)).GetProperty("totalCount").GetInt32());
        await Json(await director.GetAsync(Relative($"management/orders/{code}")), HttpStatusCode.OK);
        foreach (var action in new[] { "status-changes", "deliveries", "cancellations", "refunds", "cylinder-replacements", "contact-attempts", "notes" })
        {
            Assert.AreEqual(HttpStatusCode.Forbidden, (await director.PostAsJsonAsync(Relative($"management/orders/{code}/{action}"), new { })).StatusCode, action);
        }

        Assert.AreEqual(HttpStatusCode.Forbidden, (await director.PostAsJsonAsync(Relative("management/pickup-codes/verifications"), new { })).StatusCode);
        foreach (var path in new[] { "management/pickup-points", "management/staff-members", "management/products" })
        {
            Assert.AreEqual(HttpStatusCode.Forbidden, (await director.GetAsync(Relative(path))).StatusCode, path);
        }

        // Ni a los clientes ni sus contratos, que filtra por punto.
        async Task<JsonElement> Customers(string pointId) => await Json(await director.GetAsync(Relative($"management/customers?pickupPointId={pointId}")), HttpStatusCode.OK);
        Assert.AreEqual(0, (await Customers(Guid.NewGuid().ToString())).GetProperty("totalCount").GetInt32());
        var customer = (await Customers(Cruces)).GetProperty("items").EnumerateArray().Single();
        var bought = customer.GetProperty("contracts").EnumerateArray().Single();
        Assert.AreEqual(1, bought.GetProperty("ordersQuantity").GetInt32());
        var contract = $"management/contracts/{bought.GetProperty("contractNumber").GetString()}";
        await Json(await director.GetAsync(Relative(contract)), HttpStatusCode.OK);
        var account = $"management/customers/{customer.GetProperty("customerId").GetGuid()}";
        foreach (var response in new[]
        {
            await director.PutAsJsonAsync(Relative(contract), new { }),
            await director.PostAsJsonAsync(Relative($"{contract}/status-changes"), new { }),
            await director.PostAsJsonAsync(Relative("management/customers"), new { }),
            await director.PutAsJsonAsync(Relative(account), new { }),
            await director.PutAsJsonAsync(Relative($"{account}/access"), new { }),
            await director.DeleteAsync(Relative(account)),
        })
        {
            Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode, response.RequestMessage!.RequestUri!.ToString());
        }

        foreach (var path in new[] { "management/sales-quotas", "management/sales-quotas/changes", "management/sales", "management/sales/statistics" })
        {
            Assert.AreEqual(HttpStatusCode.Forbidden, (await manager.GetAsync(Relative(path))).StatusCode, path);
        }
    }

    [TestMethod]
    public async Task AManagerOnlySeesAndChangesTheOrdersOfTheirPickupPoints()
    {
        await using var factory = await NewFactory("comgas_host_manager_point");
        using var client = await factory.CreateCustomerClient();
        using var own = await SignedIn(factory, "Manager", Cruces);
        var points = (await Json(await client.GetAsync(Relative("pickup-points")), HttpStatusCode.OK)).EnumerateArray();
        var elsewhereId = points.Select(point => point.GetProperty("pickupPointId").GetString()!).First(id => id != Cruces);
        using var other = await SignedIn(factory, "Manager", elsewhereId);
        using var several = await SignedIn(factory, "Manager", elsewhereId, Cruces);
        using var unassigned = await SignedIn(factory, "Manager");
        var form = TestOrdersApi.Order(await ComgasApiFactory.NewContact(client), await TestOrdersApi.ProductId(client, "cilindro-nuevo-10kg"), 1);
        var placed = await Json(await client.PostAsJsonAsync(Relative("orders"), form), HttpStatusCode.Created);
        var code = placed.GetProperty("reservationCode").GetString()!;
        var contract = placed.GetProperty("order").GetProperty("contract").GetProperty("contractNumber").GetString()!;
        await Pay(client, code);
        var verification = (await Json(await client.GetAsync(Relative($"orders/{code}/pickup-code")), HttpStatusCode.OK)).GetProperty("verificationCode").GetString();
        var version = Version(await Json(await own.GetAsync(Relative($"management/orders/{code}")), HttpStatusCode.OK));

        async Task<(int Orders, int Counted, int Points, int Customers)> Seen(HttpClient manager) => (
            (await Json(await manager.GetAsync(Relative("management/orders")), HttpStatusCode.OK)).GetProperty("totalCount").GetInt32(),
            (await Json(await manager.GetAsync(Relative("management/orders/status-counts")), HttpStatusCode.OK)).EnumerateArray().Sum(item => item.GetProperty("ordersQuantity").GetInt32()),
            (await Json(await manager.GetAsync(Relative("management/orders/pickup-points")), HttpStatusCode.OK)).GetArrayLength(),
            (await Json(await manager.GetAsync(Relative("management/customers")), HttpStatusCode.OK)).GetProperty("totalCount").GetInt32());

        Assert.AreEqual((1, 1, 1, 1), await Seen(own));
        Assert.AreEqual((1, 1, 2, 1), await Seen(several), "Un punto puede tener varios gestores, y un gestor varios puntos.");
        foreach (var (manager, ids) in new (HttpClient, string[])[] { (own, [Cruces]), (several, [Cruces, elsewhereId]), (unassigned, []) })
        {
            var seen = (await Json(await manager.GetAsync(Relative("management/pickup-points")), HttpStatusCode.OK)).EnumerateArray();
            CollectionAssert.AreEquivalent(ids, seen.Select(point => point.GetProperty("pickupPointId").GetString()).ToArray(), "Solo sus puntos.");
        }

        Assert.AreEqual(1, (await Json(await several.GetAsync(Relative($"management/customers?pickupPointId={Cruces}")), HttpStatusCode.OK)).GetProperty("totalCount").GetInt32());
        Assert.AreEqual(0, (await Json(await several.GetAsync(Relative($"management/customers?pickupPointId={elsewhereId}")), HttpStatusCode.OK)).GetProperty("totalCount").GetInt32());
        await Json(await several.GetAsync(Relative($"management/orders/{code}")), HttpStatusCode.OK);
        await Json(await own.GetAsync(Relative($"management/contracts/{contract}")), HttpStatusCode.OK);
        foreach (var (manager, pointCount) in new[] { (other, 1), (unassigned, 0) })
        {
            Assert.AreEqual((0, 0, pointCount, 0), await Seen(manager));
            Assert.AreEqual(0, (await Json(await manager.GetAsync(Relative($"management/orders?pickupPointId={Cruces}")), HttpStatusCode.OK)).GetProperty("totalCount").GetInt32(), "El filtro no se salta el límite.");
            Assert.AreEqual(0, (await Json(await manager.GetAsync(Relative($"management/customers?pickupPointId={Cruces}")), HttpStatusCode.OK)).GetProperty("totalCount").GetInt32(), "El filtro no se salta el límite.");
            Assert.AreEqual(HttpStatusCode.NotFound, (await manager.GetAsync(Relative($"management/orders/{code}"))).StatusCode);
            Assert.AreEqual(HttpStatusCode.NotFound, (await manager.GetAsync(Relative($"management/contracts/{contract}"))).StatusCode);
            foreach (var (action, body) in new (string, object)[]
            {
                ("status-changes", new { TargetStatus = "InWarehouse", RowVersion = version }),
                ("cancellations", new { Reason = "x", RowVersion = version }),
                ("contact-attempts", new { Channel = "Phone", Result = "NoAnswer" }),
                ("notes", new { Note = "x" }),
                ("cylinder-replacements", new { ReturnedSerialNumber = "A", DeliveredCylinder = new { SerialNumber = "B", GrossWeightKilograms = 20 }, Reason = "x", RowVersion = version }),
            })
            {
                Assert.AreEqual(HttpStatusCode.NotFound, (await manager.PostAsJsonAsync(Relative($"management/orders/{code}/{action}"), body)).StatusCode, action);
            }

            var elsewhere = await manager.PostAsJsonAsync(Relative("management/pickup-codes/verifications"), new { ReservationCode = code, VerificationCode = verification });
            Assert.AreEqual("OrderAtAnotherPickupPoint", (await Json(elsewhere, HttpStatusCode.Conflict)).GetProperty("code").GetString());
        }
    }

    [TestMethod]
    public async Task AManagerSeesTheOrdersOfAPickupPointOnlyWhileItIsTheirs()
    {
        await using var factory = await NewFactory("comgas_host_manager_changes");
        using var client = await factory.CreateCustomerClient();
        using var manager = await SignedIn(factory, "Manager", Cruces);
        using var admin = await SignedIn(factory, "Administrator");
        using var director = await SignedIn(factory, "AdministrativeDirector");
        var elsewhereId = (await Json(await client.GetAsync(Relative("pickup-points")), HttpStatusCode.OK)).EnumerateArray()
            .Select(point => point.GetProperty("pickupPointId").GetString()!).First(id => id != Cruces);
        var form = TestOrdersApi.Order(await ComgasApiFactory.NewContact(client), await TestOrdersApi.ProductId(client, "cilindro-nuevo-10kg"), 1);
        var code = (await Json(await client.PostAsJsonAsync(Relative("orders"), form), HttpStatusCode.Created)).GetProperty("reservationCode").GetString()!;
        await Pay(client, code);
        var user = await Json(await manager.GetAsync(Relative("accounts/me")), HttpStatusCode.OK);

        async Task Assign(params string[] pickupPointIds)
        {
            using var changed = await admin.PutAsJsonAsync(Relative($"management/staff-members/{user.GetProperty("userId").GetString()}"), new
            {
                email = user.GetProperty("email").GetString(),
                fullName = user.GetProperty("fullName").GetString(),
                role = "Manager",
                pickupPointIds,
            });
            Assert.IsTrue(changed.IsSuccessStatusCode, await changed.Content.ReadAsStringAsync());
        }

        async Task<int> Orders(HttpClient staff) =>
            (await Json(await staff.GetAsync(Relative("management/orders")), HttpStatusCode.OK)).GetProperty("totalCount").GetInt32();

        // Con la misma sesión abierta: se lo quitan y se lo vuelven a poner.
        foreach (var (points, seen, detail) in new (string[], int, HttpStatusCode)[]
        {
            ([Cruces], 1, HttpStatusCode.OK),
            ([elsewhereId], 0, HttpStatusCode.NotFound),
            ([elsewhereId, Cruces], 1, HttpStatusCode.OK),
        })
        {
            await Assign(points);
            Assert.AreEqual(seen, await Orders(manager));
            Assert.AreEqual(detail, (await manager.GetAsync(Relative($"management/orders/{code}"))).StatusCode);
            var own = (await Json(await manager.GetAsync(Relative("accounts/me")), HttpStatusCode.OK)).GetProperty("pickupPointIds").EnumerateArray();
            CollectionAssert.AreEquivalent(points, own.Select(id => id.GetString()).ToArray());

            // La administración y la dirección comercial ven siempre los de todos los puntos.
            Assert.AreEqual(1, await Orders(admin));
            Assert.AreEqual(1, await Orders(director));
        }
    }

    private static async Task<ComgasApiFactory> NewFactory(string name)
    {
        var database = HostDatabase.For(name);
        await HostAssembly.PrepareDatabase(database);
        return new ComgasApiFactory(database);
    }

    private static async Task<HttpClient> SignedIn(ComgasApiFactory factory, string role, params string[] pickupPointIds)
    {
        var client = factory.CreateHttpsClient();
        using var signIn = await client.GetAsync(Relative($"probe/sign-in/{role}?{string.Join('&', pickupPointIds.Select(id => $"pickupPointId={id}"))}"));
        signIn.EnsureSuccessStatusCode();
        await ComgasApiFactory.RefreshToken(client);
        return client;
    }

    private static async Task Pay(HttpClient client, string code)
    {
        var url = (await Json(await client.PostAsync(Relative($"orders/{code}/payments"), null), HttpStatusCode.Created)).GetProperty("url").GetString()!;
        var paymentId = url["/test-payment/".Length..url.IndexOf('?', StringComparison.Ordinal)];
        using var paid = await client.PutAsJsonAsync(Relative($"fake-payments/{paymentId}/result"), new { Succeeded = true });
        paid.EnsureSuccessStatusCode();
    }

    private static (int Available, int AwaitingPayment, int Sold) Quantities(JsonElement quota) => (
        quota.GetProperty("availableQuantity").GetInt32(),
        quota.GetProperty("awaitingPaymentQuantity").GetInt32(),
        quota.GetProperty("soldQuantity").GetInt32());

    private static int Version(JsonElement item) => item.GetProperty("rowVersion").GetInt32();

    private static Uri Relative(string path) => new(path, UriKind.Relative);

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
