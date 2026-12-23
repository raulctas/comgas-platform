using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Comgas.Domain.Contracts;
using Comgas.Infrastructure.Persistence;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Host.Tests;

/// <summary>
/// HU-06 (comprar): solo un cliente con el correo confirmado compra, y solo para sus contratos; el pedido sigue las reglas
/// de compra, guarda quién recoge y la compra repetida no duplica. «Mis pedidos» lista y abre los pedidos de la cuenta.
/// </summary>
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
        using var client = await Factory.CreateCustomerClient();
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
        var pickup = detail.GetProperty("pickupPerson");
        Assert.IsTrue(pickup.GetProperty("isHolder").GetBoolean());
        Assert.AreEqual("M. Pérez G.", pickup.GetProperty("fullName").GetString());
        Assert.AreEqual("*******2345", pickup.GetProperty("nationalIdMasked").GetString());
    }

    [TestMethod]
    public async Task OnlyAConfirmedCustomerBuysAndOnlyForTheContractsOfTheAccount()
    {
        using var client = await Factory.CreateCustomerClient();
        var cylinder = await ProductId(client, "cilindro-nuevo-10kg");
        using var anonymous = Factory.CreateHttpsClient();
        await ComgasApiFactory.RefreshToken(anonymous);
        using var owner = await Factory.CreateCustomerClient();
        var notMine = await NewContract(owner);
        using var unconfirmed = await Factory.CreateCustomerClient(confirmed: false);
        var unconfirmedOwn = await NewContract(unconfirmed);

        using var otherAccount = await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(notMine, cylinder, 1));
        using var otherOptions = await client.GetAsync(new Uri($"contracts/{notMine}/purchase-options", UriKind.Relative));
        using var notConfirmed = await unconfirmed.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(unconfirmedOwn, cylinder, 1));
        using var withoutSession = await anonymous.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(notMine, cylinder, 1));
        using var optionsWithoutSession = await anonymous.GetAsync(new Uri($"contracts/{notMine}/purchase-options", UriKind.Relative));

        Assert.AreEqual("ContractNotFound", (await Json(otherAccount, HttpStatusCode.NotFound)).GetProperty("code").GetString());
        Assert.AreEqual("ContractNotFound", (await Json(otherOptions, HttpStatusCode.NotFound)).GetProperty("code").GetString());
        Assert.AreEqual("EmailNotConfirmed", (await Json(notConfirmed, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        Assert.AreEqual(HttpStatusCode.Unauthorized, withoutSession.StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, optionsWithoutSession.StatusCode);

        // Tampoco con un contrato sin cuenta, de cuando se contrataba sin ella: antes hay que añadirlo.
        await using (var database = Database())
        {
            await database.Set<Contract>()
                .Where(contract => contract.Number == ContractNumber.Parse(notMine))
                .ExecuteUpdateAsync(update => update.SetProperty(contract => contract.OwnerUserId, (Guid?)null));
        }

        using var withoutOwner = await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(notMine, cylinder, 1));
        using var withoutOwnerOptions = await client.GetAsync(new Uri($"contracts/{notMine}/purchase-options", UriKind.Relative));
        Assert.AreEqual(HttpStatusCode.NotFound, withoutOwner.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, withoutOwnerOptions.StatusCode);
    }

    [TestMethod]
    public async Task AnAuthorizedPersonCollectsAndTheOrdersOfTheAccountAreListedAndOpened()
    {
        using var client = await Factory.CreateCustomerClient();
        var number = await NewContract(client);
        var cylinder = await ProductId(client, "cilindro-nuevo-10kg");
        var first = await Json(await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(number, cylinder, 1)), HttpStatusCode.Created);
        var authorized = Order(number, cylinder, 1) with { Pickup = new PickupForm(" Pedro Gómez ", "90010154321") };
        var second = await Json(await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), authorized), HttpStatusCode.Created);
        using var badCarne = await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(number, cylinder, 1) with { Pickup = new PickupForm("Pedro", "123") });
        var code = second.GetProperty("reservationCode").GetString()!;

        var pickup = second.GetProperty("order").GetProperty("pickupPerson");
        Assert.IsFalse(pickup.GetProperty("isHolder").GetBoolean());
        Assert.AreEqual("Pedro Gómez", pickup.GetProperty("fullName").GetString());
        Assert.AreEqual("*******4321", pickup.GetProperty("nationalIdMasked").GetString());
        Assert.AreEqual("Validation", (await Json(badCarne, HttpStatusCode.BadRequest)).GetProperty("code").GetString());

        var page = await Json(await client.GetAsync(new Uri("orders", UriKind.Relative)), HttpStatusCode.OK);
        var items = page.GetProperty("items").EnumerateArray().ToList();
        Assert.AreEqual(2, page.GetProperty("totalCount").GetInt32());
        CollectionAssert.AreEqual(
            new[] { code, first.GetProperty("reservationCode").GetString() },
            items.Select(item => item.GetProperty("reservationCode").GetString()).ToArray());
        Assert.AreEqual(number, items[0].GetProperty("contractNumber").GetString());
        Assert.AreEqual("Cruces", items[0].GetProperty("municipalityName").GetString());
        Assert.AreEqual(1, items[0].GetProperty("itemsQuantity").GetInt32());
        Assert.AreEqual(105m, items[0].GetProperty("total").GetProperty("amount").GetDecimal());
        var placed = await Json(await client.GetAsync(new Uri("orders?status=Placed&pageSize=1", UriKind.Relative)), HttpStatusCode.OK);
        Assert.AreEqual(2, placed.GetProperty("totalPages").GetInt32());
        var none = await Json(await client.GetAsync(new Uri("orders?status=Delivered", UriKind.Relative)), HttpStatusCode.OK);
        Assert.AreEqual(0, none.GetProperty("totalCount").GetInt32());

        var detail = await Json(await client.GetAsync(new Uri($"orders/{code}", UriKind.Relative)), HttpStatusCode.OK);
        Assert.AreEqual("Pedro Gómez", detail.GetProperty("pickupPerson").GetProperty("fullName").GetString());

        // Otro cliente no ve el pedido ni en su lista ni por el código; con el token del pedido, sí se abre.
        using var other = await Factory.CreateCustomerClient();
        Assert.AreEqual(0, (await Json(await other.GetAsync(new Uri("orders", UriKind.Relative)), HttpStatusCode.OK)).GetProperty("totalCount").GetInt32());
        Assert.AreEqual(HttpStatusCode.NotFound, (await other.GetAsync(new Uri($"orders/{code}", UriKind.Relative))).StatusCode);
        using var anonymous = Factory.CreateHttpsClient();
        Assert.AreEqual(HttpStatusCode.NotFound, (await anonymous.GetAsync(new Uri($"orders/{code}", UriKind.Relative))).StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, (await anonymous.GetAsync(new Uri("orders/NOEXISTE", UriKind.Relative))).StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(new Uri("orders", UriKind.Relative))).StatusCode);
        using var withToken = new HttpRequestMessage(HttpMethod.Get, new Uri($"orders/{code}", UriKind.Relative));
        withToken.Headers.Add("X-Order-Access-Token", second.GetProperty("accessToken").GetString());
        Assert.AreEqual(code, (await Json(await anonymous.SendAsync(withToken), HttpStatusCode.OK)).GetProperty("reservationCode").GetString());
    }

    [TestMethod]
    public async Task ThePurchaseRulesOfTheContractAreEnforced()
    {
        using var client = await Factory.CreateCustomerClient();
        var number = await NewContract(client);
        var cylinder = await ProductId(client, "cilindro-nuevo-10kg");

        using var tooMany = await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(number, cylinder, 3));
        using var refill = await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(number, await ProductId(client, "recarga-10kg"), 1));
        using var unknownContract = await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order("CG-2027-999999-7", cylinder, 1));
        using var unknownPoint = await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(number, cylinder, 1) with { PickupPointId = Guid.CreateVersion7() });
        using var withoutTerms = await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(number, cylinder, 1) with { AcceptsTerms = false });
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        using var withoutToken = await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(number, cylinder, 1));

        Assert.AreEqual("CylinderLimitExceeded", (await Json(tooMany, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        Assert.AreEqual("RefillExceedsHeldCylinders", (await Json(refill, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        Assert.AreEqual("ContractNotFound", (await Json(unknownContract, HttpStatusCode.NotFound)).GetProperty("code").GetString());
        Assert.AreEqual("PickupPointNotFound", (await Json(unknownPoint, HttpStatusCode.NotFound)).GetProperty("code").GetString());
        Assert.AreEqual("Validation", (await Json(withoutTerms, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        Assert.AreEqual(HttpStatusCode.BadRequest, withoutToken.StatusCode);
    }

    internal static OrderForm Order(string contractNumber, Guid productId, int quantity) => new(
        contractNumber,
        Guid.Parse(CrucesPoint),
        [new OrderLineForm(productId, quantity)],
        new PayerForm("Ana Payer", "ana@example.com", null, "ES"),
        "es",
        true,
        Guid.CreateVersion7(),
        null);

    private static ComgasDbContext Database()
    {
        var options = new DbContextOptionsBuilder<ComgasDbContext>();
        options.UseComgasMySql(HostDatabase.Value);
        return new ComgasDbContext(options.Options);
    }

    internal static async Task<string> NewContract(HttpClient client)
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

    internal static async Task<Guid> ProductId(HttpClient client, string slug)
    {
        var products = await Json(await client.GetAsync(new Uri("products", UriKind.Relative)), HttpStatusCode.OK);
        return products.EnumerateArray().Single(product => product.GetProperty("slug").GetString() == slug).GetProperty("productId").GetGuid();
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

    internal sealed record OrderForm(string ContractNumber, Guid PickupPointId, IReadOnlyList<OrderLineForm> Lines, PayerForm Payer, string LanguageCode, bool AcceptsTerms, Guid IdempotencyKey, PickupForm? Pickup);

    internal sealed record PickupForm(string FullName, string NationalId);

    internal sealed record OrderLineForm(Guid ProductId, int ItemsQuantity);

    internal sealed record PayerForm(string FullName, string Email, string? Phone, string CountryId);
}
