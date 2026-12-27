using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Comgas.Host.Tests;

/// <summary>Productos en el panel: el administrador cambia precios y deja de vender, y queda registrado.</summary>
[TestClass]
public sealed class TestManagedProductsApi
{
    private const string Refill = "recarga-10kg";

    [TestMethod]
    public async Task ThePriceChangesOnTheWebButNotInTheOrdersAlreadyPlaced()
    {
        // Con su propia base de datos: los demás tests cuentan con los precios de arranque.
        var database = HostDatabase.For("comgas_host_products");
        await HostAssembly.PrepareDatabase(database);
        await using var factory = new ComgasApiFactory(database);
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SampleOrders>().CreateAsync(null, CancellationToken.None);
        using var admin = await SignedIn(factory, "Administrator");
        using var visitor = factory.CreateHttpsClient();
        async Task<string> Orders() => (await Json(await admin.GetAsync(Relative("management/orders?pageSize=100")), HttpStatusCode.OK)).GetProperty("items").GetRawText();
        async Task<List<JsonElement>> Changes() => [.. (await Json(await admin.GetAsync(Relative("management/products/changes")), HttpStatusCode.OK)).EnumerateArray()];

        var ordersBefore = await Orders();
        var product = await Product(admin);
        Assert.AreEqual(39m, Price(product));
        Assert.IsTrue(product.GetProperty("isActive").GetBoolean());
        Assert.AreEqual(0, (await Changes()).Count);

        var updated = await Json(await Update(admin, product, 42.5m, true), HttpStatusCode.OK);
        Assert.AreEqual(42.5m, Price(updated));
        Assert.AreEqual(42.5m, Price(await Json(await visitor.GetAsync(Relative($"products/{Refill}")), HttpStatusCode.OK)));
        Assert.AreEqual(ordersBefore, await Orders());

        using var stale = await Update(admin, product, 50m, true);
        Assert.AreEqual(HttpStatusCode.Conflict, stale.StatusCode, "Otra persona lo cambió antes.");

        var stopped = await Json(await Update(admin, updated, 42.5m, false), HttpStatusCode.OK);
        using var hidden = await visitor.GetAsync(Relative($"products/{Refill}"));
        Assert.AreEqual(HttpStatusCode.NotFound, hidden.StatusCode);
        Assert.AreEqual(3, (await Json(await admin.GetAsync(Relative("management/products")), HttpStatusCode.OK)).GetArrayLength(), "En el panel sigue.");
        await Json(await Update(admin, stopped, 42.5m, true), HttpStatusCode.OK);
        Assert.AreEqual(HttpStatusCode.OK, (await visitor.GetAsync(Relative($"products/{Refill}"))).StatusCode);

        var changes = await Changes();
        CollectionAssert.AreEqual(new bool?[] { true, false, null }, changes.Select(IsActiveTo).ToArray(), "Los más recientes primero.");
        var price = changes[2];
        Assert.AreEqual("Recarga de 10 kg", price.GetProperty("productName").GetProperty("es").GetString());
        Assert.AreEqual(39m, price.GetProperty("priceFrom").GetProperty("amount").GetDecimal());
        Assert.AreEqual(42.5m, price.GetProperty("priceTo").GetProperty("amount").GetDecimal());
        Assert.IsFalse(string.IsNullOrEmpty(price.GetProperty("authorName").GetString()));
        Assert.AreEqual(JsonValueKind.Null, changes[0].GetProperty("priceTo").ValueKind);
    }

    [TestMethod]
    public async Task ANewProductIsSoldEverywhereAndLeavesTheHistoryWhenDeleted()
    {
        var database = HostDatabase.For("comgas_host_new_products");
        await HostAssembly.PrepareDatabase(database);
        await using var factory = new ComgasApiFactory(database);
        using var admin = await SignedIn(factory, "Administrator");
        using var customer = await factory.CreateCustomerClient();
        var form = new { name = "Manguera de gas", nameEnglish = "Gas hose", description = "Dos metros de manguera.", descriptionEnglish = "Two metres of hose.", type = "InstallationModule", price = 8.5m };

        var created = await Json(await admin.PostAsJsonAsync(Relative("management/products"), form), HttpStatusCode.Created);
        var id = created.GetProperty("productId").GetGuid();
        Assert.AreEqual("manguera-de-gas", created.GetProperty("slug").GetString());
        var points = await Json(await customer.GetAsync(Relative("pickup-points")), HttpStatusCode.OK);
        Assert.IsTrue(points.EnumerateArray().All(point => point.GetProperty("availableProductIds").EnumerateArray().Any(item => item.GetGuid() == id)));

        // Hasta que alguien pone su cupo, sale agotado.
        Assert.IsTrue(points.EnumerateArray().All(point => point.GetProperty("soldOutProductIds").EnumerateArray().Any(item => item.GetGuid() == id)));
        foreach (var point in points.EnumerateArray())
        {
            var quota = Relative($"management/sales-quotas/{point.GetProperty("pickupPointId").GetGuid()}/{id}");
            Assert.AreEqual(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync(quota, new { availableQuantity = 5 })).StatusCode);
        }

        // Se compra, y el pedido conserva el nombre aunque luego cambie.
        var order = TestOrdersApi.Order(await ComgasApiFactory.NewContact(customer), id, 1);
        var placed = (await Json(await customer.PostAsJsonAsync(Relative("orders"), order), HttpStatusCode.Created)).GetProperty("order");
        Assert.AreEqual("Gas hose", placed.GetProperty("lines")[0].GetProperty("name").GetProperty("en").GetString());

        var texts = new { name = "Manguera", nameEnglish = "Hose", description = "Dos metros.", descriptionEnglish = "Two metres.", rowVersion = created.GetProperty("rowVersion").GetInt32() };
        var renamed = await Json(await admin.PutAsJsonAsync(Relative($"management/products/{id}/texts"), texts), HttpStatusCode.OK);
        Assert.AreEqual("Hose", renamed.GetProperty("name").GetProperty("en").GetString());
        Assert.AreEqual(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(Relative($"management/products/{id}/texts"), texts)).StatusCode);

        Assert.AreEqual(HttpStatusCode.NoContent, (await admin.DeleteAsync(Relative($"management/products/{id}"))).StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, (await customer.GetAsync(Relative("products/manguera-de-gas"))).StatusCode);
        points = await Json(await customer.GetAsync(Relative("pickup-points")), HttpStatusCode.OK);
        Assert.IsFalse(points.EnumerateArray().Any(point => point.GetProperty("availableProductIds").EnumerateArray().Any(item => item.GetGuid() == id)));
        var kept = await Json(await customer.GetAsync(Relative($"orders/{placed.GetProperty("reservationCode").GetString()}")), HttpStatusCode.OK);
        Assert.AreEqual("Manguera de gas", kept.GetProperty("lines")[0].GetProperty("name").GetProperty("es").GetString());
        var change = (await Json(await admin.GetAsync(Relative("management/products/changes")), HttpStatusCode.OK))[0];
        Assert.AreEqual("Manguera", change.GetProperty("productName").GetProperty("es").GetString());
        Assert.IsFalse(change.GetProperty("isActiveTo").GetBoolean());

        // Uno de los de arranque tampoco vuelve al desplegar.
        var refill = (await Product(admin)).GetProperty("productId").GetGuid();
        Assert.AreEqual(HttpStatusCode.NoContent, (await admin.DeleteAsync(Relative($"management/products/{refill}"))).StatusCode);
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ReferenceDataSeeder>().LoadAsync(includeDevelopmentOnly: true, CancellationToken.None);
        Assert.AreEqual(2, (await Json(await admin.GetAsync(Relative("management/products")), HttpStatusCode.OK)).GetArrayLength());
    }

    [TestMethod]
    public async Task OnlyAdministratorsManageProductsAndThePriceHasLimits()
    {
        await using var factory = new ComgasApiFactory();
        using var anonymous = factory.CreateHttpsClient();
        using var manager = await SignedIn(factory, "Manager");
        using var admin = await SignedIn(factory, "Administrator");
        var product = await Product(admin);

        foreach (var path in new[] { "management/products", "management/products/changes" })
        {
            Assert.AreEqual(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Relative(path))).StatusCode);
            Assert.AreEqual(HttpStatusCode.Forbidden, (await manager.GetAsync(Relative(path))).StatusCode);
        }

        var productPath = $"management/products/{product.GetProperty("productId").GetGuid()}";
        Assert.AreEqual(HttpStatusCode.Forbidden, (await manager.PostAsJsonAsync(Relative("management/products"), new { })).StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, (await manager.PutAsJsonAsync(Relative($"{productPath}/texts"), new { })).StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, (await manager.DeleteAsync(Relative(productPath))).StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, (await Update(manager, product, 1m, true)).StatusCode);
        Assert.AreEqual(HttpStatusCode.BadRequest, (await Update(admin, product, 0m, true)).StatusCode);
        Assert.AreEqual(HttpStatusCode.BadRequest, (await Update(admin, product, 10_000.01m, true)).StatusCode);
        using var unknown = await admin.PutAsJsonAsync(Relative($"management/products/{Guid.CreateVersion7()}"), new { price = 1, isActive = true, rowVersion = 0 });
        Assert.AreEqual(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.AreEqual(39m, Price(await Product(admin)));
    }

    private static bool? IsActiveTo(JsonElement change)
    {
        var value = change.GetProperty("isActiveTo");
        return value.ValueKind == JsonValueKind.Null ? null : value.GetBoolean();
    }

    private static decimal Price(JsonElement product) => product.GetProperty("price").GetProperty("amount").GetDecimal();

    private static async Task<JsonElement> Product(HttpClient admin) =>
        (await Json(await admin.GetAsync(Relative("management/products")), HttpStatusCode.OK)).EnumerateArray().Single(item => item.GetProperty("slug").GetString() == Refill);

    private static Task<HttpResponseMessage> Update(HttpClient client, JsonElement product, decimal price, bool isActive) =>
        client.PutAsJsonAsync(
            Relative($"management/products/{product.GetProperty("productId").GetGuid()}"),
            new { price, isActive, rowVersion = product.GetProperty("rowVersion").GetInt32() });

    private static Uri Relative(string path) => new(path, UriKind.Relative);

    private static async Task<HttpClient> SignedIn(ComgasApiFactory factory, string role)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = true });
        using var signIn = await client.GetAsync(Relative($"probe/sign-in/{role}"));
        await ComgasApiFactory.RefreshToken(client);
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
