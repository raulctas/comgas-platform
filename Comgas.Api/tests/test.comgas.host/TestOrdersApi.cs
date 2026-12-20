using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Comgas.Infrastructure.Persistence.Seed;

namespace Comgas.Host.Tests;

/// <summary>HU-06 (comprar): el pedido se crea con las reglas de compra del contrato y la compra repetida no duplica.</summary>
[TestClass]
public sealed class TestOrdersApi
{
    private const string CrucesPoint = "0193e2c0-0003-7000-8000-000000000004";
    private static readonly ComgasApiFactory Factory = new();

    [ClassCleanup]
    public static void DisposeFactory() => Factory.Dispose();

    [TestMethod]
    public async Task AFamilyBuysACylinderAndRepeatingTheOrderDoesNotDuplicateIt()
    {
        using var client = await WithToken();
        var number = await NewContract(client);
        var order = Order(number, await ProductId(client, "cilindro-nuevo-10kg"), 1);

        var first = await Json(await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), order), HttpStatusCode.Created);
        var repeated = await Json(await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), order), HttpStatusCode.Created);

        var code = first.GetProperty("reservationCode").GetString()!;
        StringAssert.Matches(code, new("^[A-Z2-9]{10}$"));
        Assert.AreEqual(code, repeated.GetProperty("reservationCode").GetString());
        Assert.AreEqual(43, first.GetProperty("accessToken").GetString()!.Length);
        Assert.AreEqual(string.Empty, repeated.GetProperty("accessToken").GetString());
        Assert.AreEqual(105m, first.GetProperty("total").GetProperty("amount").GetDecimal());
        var detail = first.GetProperty("order");
        Assert.AreEqual("Placed", detail.GetProperty("status").GetString());
        Assert.AreEqual(number, detail.GetProperty("contract").GetProperty("contractNumber").GetString());
        Assert.AreEqual("a***@example.com", detail.GetProperty("payer").GetProperty("emailMasked").GetString());
        Assert.AreEqual(CrucesPoint, detail.GetProperty("pickupPoint").GetProperty("pickupPointId").GetString());
        Assert.IsFalse(detail.GetRawText().Contains("85010112345", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ThePurchaseRulesOfTheContractAreEnforced()
    {
        using var client = await WithToken();
        var number = await NewContract(client);
        var cylinder = await ProductId(client, "cilindro-nuevo-10kg");

        using var tooMany = await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(number, cylinder, 3));
        using var refill = await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(number, await ProductId(client, "recarga-10kg"), 1));
        using var unknownContract = await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order("CG-2027-999999-7", cylinder, 1));
        using var unknownPoint = await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(number, cylinder, 1) with { PickupPointId = Guid.CreateVersion7() });
        using var withoutTerms = await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(number, cylinder, 1) with { AcceptsTerms = false });
        using var anonymous = Factory.CreateHttpsClient();
        using var withoutToken = await anonymous.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(number, cylinder, 1));

        Assert.AreEqual("CylinderLimitExceeded", (await Json(tooMany, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        Assert.AreEqual("RefillExceedsHeldCylinders", (await Json(refill, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        Assert.AreEqual("ContractNotFound", (await Json(unknownContract, HttpStatusCode.NotFound)).GetProperty("code").GetString());
        Assert.AreEqual("PickupPointNotFound", (await Json(unknownPoint, HttpStatusCode.NotFound)).GetProperty("code").GetString());
        Assert.AreEqual("Validation", (await Json(withoutTerms, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        Assert.AreEqual(HttpStatusCode.BadRequest, withoutToken.StatusCode);
    }

    private static OrderForm Order(string contractNumber, Guid productId, int quantity) => new(
        contractNumber,
        Guid.Parse(CrucesPoint),
        [new OrderLineForm(productId, quantity)],
        new PayerForm("Ana Payer", "ana@example.com", null, "ES"),
        "es",
        true,
        Guid.CreateVersion7());

    private static async Task<string> NewContract(HttpClient client)
    {
        var form = new
        {
            Segment = "Family",
            HolderFullName = "María Pérez García",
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
        var created = await Json(await client.PostAsJsonAsync(new Uri("contracts", UriKind.Relative), form), HttpStatusCode.Created);
        return created.GetProperty("contractNumber").GetString()!;
    }

    private static async Task<Guid> ProductId(HttpClient client, string slug)
    {
        var products = await Json(await client.GetAsync(new Uri("products", UriKind.Relative)), HttpStatusCode.OK);
        return products.EnumerateArray().Single(product => product.GetProperty("slug").GetString() == slug).GetProperty("productId").GetGuid();
    }

    private static async Task<HttpClient> WithToken()
    {
        var client = Factory.CreateHttpsClient();
        using var token = await client.GetAsync(new Uri("antiforgery-token", UriKind.Relative));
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

    private sealed record OrderForm(string ContractNumber, Guid PickupPointId, IReadOnlyList<OrderLineForm> Lines, PayerForm Payer, string LanguageCode, bool AcceptsTerms, Guid IdempotencyKey);

    private sealed record OrderLineForm(Guid ProductId, int ItemsQuantity);

    private sealed record PayerForm(string FullName, string Email, string? Phone, string CountryId);
}
