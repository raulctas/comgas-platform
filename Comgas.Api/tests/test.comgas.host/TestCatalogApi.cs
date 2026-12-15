using System.Net;
using System.Text.Json;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.Extensions.DependencyInjection;

namespace Comgas.Host.Tests;

/// <summary>
/// HU-01 (ver productos y precios) y HU-02 (ver dónde recoger): el catálogo público, sin sesión, con los datos de arranque.
/// </summary>
[TestClass]
public sealed class TestCatalogApi
{
    private static readonly ComgasApiFactory Factory = new();

    [ClassInitialize]
    public static async Task LoadReferenceData(TestContext context)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ReferenceDataSeeder>().LoadAsync(CancellationToken.None);
    }

    [ClassCleanup]
    public static void DisposeFactory() => Factory.Dispose();

    [TestMethod]
    public async Task AnyoneSeesTheProductsAndTheirPrices()
    {
        using var client = Factory.CreateHttpsClient();

        var products = await Json(client, "products");
        var refill = await Json(client, "products/recarga-10kg");
        using var unknown = await client.GetAsync(new Uri("products/no-existe", UriKind.Relative));
        using var invalid = await client.GetAsync(new Uri("products/NO", UriKind.Relative));

        CollectionAssert.AreEqual(
            new[] { "cilindro-nuevo-10kg", "recarga-10kg", "modulo-instalacion" },
            products.EnumerateArray().Select(product => product.GetProperty("slug").GetString()).ToArray());
        Assert.AreEqual("Refill", refill.GetProperty("type").GetString());
        Assert.AreEqual(39, refill.GetProperty("price").GetProperty("amount").GetDecimal());
        Assert.AreEqual("USD", refill.GetProperty("price").GetProperty("currencyId").GetString());
        Assert.AreEqual(JsonValueKind.Null, products[2].GetProperty("weightKilograms").ValueKind);
        Assert.AreEqual(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, invalid.StatusCode);
    }

    [TestMethod]
    public async Task AnyoneSeesWhereToPickUp()
    {
        using var client = Factory.CreateHttpsClient();
        var cienfuegos = CubaDivision.ProvinceId(6);

        var provinces = await Json(client, "provinces");
        var municipalities = await Json(client, $"provinces/{cienfuegos}/municipalities");
        var points = await Json(client, $"pickup-points?provinceId={cienfuegos}");
        var cruces = await Json(client, $"pickup-points?municipalityId={CubaDivision.MunicipalityId(6, 4)}");
        using var unknownProvince = await client.GetAsync(new Uri($"provinces/{Guid.CreateVersion7()}/municipalities", UriKind.Relative));
        using var withoutFilter = await client.GetAsync(new Uri("pickup-points", UriKind.Relative));

        Assert.AreEqual(16, provinces.GetArrayLength());
        Assert.IsTrue(provinces.EnumerateArray().Single(province => province.GetProperty("name").GetString() == "Cienfuegos").GetProperty("hasCoverage").GetBoolean());
        Assert.AreEqual(8, municipalities.GetArrayLength());
        Assert.AreEqual(9, points.GetArrayLength());
        var point = cruces.EnumerateArray().First();
        Assert.AreEqual("CFG-CRU", point.GetProperty("code").GetString());
        Assert.IsTrue(point.GetProperty("isProvisional").GetBoolean());
        Assert.AreEqual("Tuesday", point.GetProperty("openingHours")[0].GetProperty("weekDay").GetString());
        Assert.AreEqual("08:00", point.GetProperty("openingHours")[0].GetProperty("opensAt").GetString());
        Assert.AreEqual(3, point.GetProperty("availableProductIds").GetArrayLength());
        Assert.AreEqual(HttpStatusCode.NotFound, unknownProvince.StatusCode);
        Assert.AreEqual(HttpStatusCode.BadRequest, withoutFilter.StatusCode);
        StringAssert.Contains(await withoutFilter.Content.ReadAsStringAsync(), "\"code\":\"Validation\"");
    }

    private static async Task<JsonElement> Json(HttpClient client, string path)
    {
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));
        var body = await response.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, body);
        return JsonDocument.Parse(body).RootElement.Clone();
    }
}
