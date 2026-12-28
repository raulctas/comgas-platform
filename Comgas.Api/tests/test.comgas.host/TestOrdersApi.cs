using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Comgas.Domain.Contracts;
using Comgas.Infrastructure.Persistence;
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
        var contact = await ComgasApiFactory.NewContact(client);
        var order = Order(contact, await ProductId(client, "cilindro-nuevo-10kg"), 1);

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
        StringAssert.Matches(detail.GetProperty("contract").GetProperty("contractNumber").GetString(), new(@"^CG-\d{4}-\d{6}-\d$"));
        Assert.AreEqual("a***@example.com", detail.GetProperty("payer").GetProperty("emailMasked").GetString());
        Assert.AreEqual(CrucesPoint, detail.GetProperty("pickupPoint").GetProperty("pickupPointId").GetString());
        Assert.IsFalse(detail.GetRawText().Contains("85010112345", StringComparison.Ordinal));
        var pickup = detail.GetProperty("pickupPerson");
        Assert.AreEqual(contact, pickup.GetProperty("contactId").GetGuid());
        Assert.AreEqual("María Pérez García", pickup.GetProperty("fullName").GetString());
        Assert.AreEqual("*******2345", pickup.GetProperty("nationalIdMasked").GetString());
    }

    [TestMethod]
    public async Task TheFirstPurchaseCreatesTheOnlyContractAndTheNextOneProposesTheSame()
    {
        using var client = await Factory.CreateCustomerClient();
        var contact = await ComgasApiFactory.NewContact(client);
        var cylinder = await ProductId(client, "cilindro-nuevo-10kg");
        var before = await Options(client);
        Assert.IsFalse(before.GetProperty("hasContract").GetBoolean());

        var first = await Json(await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(contact, cylinder, 2)), HttpStatusCode.Created);
        var second = await Json(await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(contact, cylinder, 1)), HttpStatusCode.Created);

        var number = Number(first);
        Assert.AreEqual(number, Number(second));
        var options = await Options(client);
        Assert.IsTrue(options.GetProperty("hasContract").GetBoolean());
        Assert.AreEqual(CrucesPoint, options.GetProperty("suggestedPickupPointId").GetString());
        Assert.AreEqual(contact, options.GetProperty("suggestedContactId").GetGuid());
        CollectionAssert.AreEqual(new[] { 2, 0, 10 }, options.GetProperty("options").EnumerateArray().Select(option => option.GetProperty("maxItemsQuantity").GetInt32()).ToArray());
        await using (var database = Database())
        {
            var contract = await database.Set<Contract>().SingleAsync(item => item.Number == ContractNumber.Parse(number));
            Assert.AreEqual("Lucía Rodríguez", contract.HolderFullName);
            var emails = await database.Set<Comgas.Domain.Emails.OutboxEmail>().AsNoTracking().ToListAsync();
            Assert.AreEqual(1, emails.Count(email => email.TemplateData.Contains(number, StringComparison.Ordinal)), "Solo la copia comercial.");
            contract.ChangeStatus(ContractStatus.Suspended);
            await database.SaveChangesAsync();
        }

        using var suspended = await client.GetAsync(new Uri("purchase-options", UriKind.Relative));
        Assert.AreEqual("ContractNotActive", (await Json(suspended, HttpStatusCode.Conflict)).GetProperty("code").GetString());

        static string Number(JsonElement placed) => placed.GetProperty("order").GetProperty("contract").GetProperty("contractNumber").GetString()!;
    }

    [TestMethod]
    public async Task OnlyAConfirmedCustomerBuysAndOnlyForTheContactsOfTheAccount()
    {
        using var client = await Factory.CreateCustomerClient();
        var cylinder = await ProductId(client, "cilindro-nuevo-10kg");
        using var anonymous = Factory.CreateHttpsClient();
        await ComgasApiFactory.RefreshToken(anonymous);
        using var owner = await Factory.CreateCustomerClient();
        var notMine = await ComgasApiFactory.NewContact(owner);
        using var unconfirmed = await Factory.CreateCustomerClient(confirmed: false);
        var unconfirmedOwn = await ComgasApiFactory.NewContact(unconfirmed);

        using var otherAccount = await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(notMine, cylinder, 1));
        using var notConfirmed = await unconfirmed.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(unconfirmedOwn, cylinder, 1));
        using var withoutSession = await anonymous.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(notMine, cylinder, 1));
        using var optionsWithoutSession = await anonymous.GetAsync(new Uri("purchase-options", UriKind.Relative));

        Assert.AreEqual(HttpStatusCode.NotFound, otherAccount.StatusCode);
        Assert.AreEqual("EmailNotConfirmed", (await Json(notConfirmed, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        Assert.AreEqual(HttpStatusCode.Unauthorized, withoutSession.StatusCode);
        Assert.IsFalse((await Json(optionsWithoutSession, HttpStatusCode.OK)).GetProperty("hasContract").GetBoolean());
    }

    [TestMethod]
    public async Task EachOrderKeepsWhoCollectsItAndTheOrdersOfTheAccountAreListedAndOpened()
    {
        using var client = await Factory.CreateCustomerClient();
        var contact = await ComgasApiFactory.NewContact(client);
        var cylinder = await ProductId(client, "cilindro-nuevo-10kg");
        var first = await Json(await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(contact, cylinder, 1)), HttpStatusCode.Created);
        var pedro = await ComgasApiFactory.NewContact(client, " Pedro Gómez ", "90010154321");
        var authorized = Order(pedro, cylinder, 1);
        var second = await Json(await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), authorized), HttpStatusCode.Created);
        var code = second.GetProperty("reservationCode").GetString()!;

        var pickup = second.GetProperty("order").GetProperty("pickupPerson");
        Assert.AreEqual(pedro, pickup.GetProperty("contactId").GetGuid());
        Assert.AreEqual("+5351234567", pickup.GetProperty("phone").GetString());
        Assert.AreEqual("Pedro Gómez", pickup.GetProperty("fullName").GetString());
        Assert.AreEqual("*******4321", pickup.GetProperty("nationalIdMasked").GetString());

        var page = await Json(await client.GetAsync(new Uri("orders", UriKind.Relative)), HttpStatusCode.OK);
        var items = page.GetProperty("items").EnumerateArray().ToList();
        Assert.AreEqual(2, page.GetProperty("totalCount").GetInt32());
        CollectionAssert.AreEqual(
            new[] { code, first.GetProperty("reservationCode").GetString() },
            items.Select(item => item.GetProperty("reservationCode").GetString()).ToArray());
        Assert.AreEqual("Pedro Gómez", items[0].GetProperty("pickupFullName").GetString());
        Assert.AreEqual("María Pérez García", items[1].GetProperty("pickupFullName").GetString());
        Assert.IsFalse(string.IsNullOrEmpty(items[0].GetProperty("pickupPointName").GetString()));
        Assert.AreEqual(1, items[0].GetProperty("itemsQuantity").GetInt32());
        var line = items[0].GetProperty("lines").EnumerateArray().Single();
        Assert.AreEqual(1, line.GetProperty("itemsQuantity").GetInt32());
        Assert.AreEqual("Cilindro nuevo con gas", line.GetProperty("name").GetProperty("es").GetString());
        Assert.AreEqual(105m, items[0].GetProperty("total").GetProperty("amount").GetDecimal());
        var placed = await Json(await client.GetAsync(new Uri("orders?status=Placed&pageSize=1", UriKind.Relative)), HttpStatusCode.OK);
        Assert.AreEqual(2, placed.GetProperty("totalPages").GetInt32());
        var none = await Json(await client.GetAsync(new Uri("orders?status=Delivered", UriKind.Relative)), HttpStatusCode.OK);
        Assert.AreEqual(0, none.GetProperty("totalCount").GetInt32());

        // Los dos listados de «Mis pedidos»: pendientes e historial, los más antiguos primero.
        async Task<string?[]> Codes(string query) =>
            [.. (await Json(await client.GetAsync(new Uri($"orders?{query}", UriKind.Relative)), HttpStatusCode.OK))
                .GetProperty("items").EnumerateArray().Select(item => item.GetProperty("reservationCode").GetString())];
        var firstCode = first.GetProperty("reservationCode").GetString();
        CollectionAssert.AreEqual(new[] { firstCode, code }, await Codes("isClosed=false&oldestFirst=true"));
        Assert.AreEqual(0, (await Codes("isClosed=true")).Length);
        using (var admin = await TestPeopleApi.SignedIn(Factory, "Administrator"))
        {
            await ComgasApiFactory.RefreshToken(admin);
            var managed = await Json(await admin.GetAsync(new Uri($"management/orders/{firstCode}", UriKind.Relative)), HttpStatusCode.OK);
            var cancellation = new { Reason = "Se arrepintió", RowVersion = managed.GetProperty("rowVersion").GetInt32() };
            await Json(await admin.PostAsJsonAsync(new Uri($"management/orders/{firstCode}/cancellations", UriKind.Relative), cancellation), HttpStatusCode.OK);
        }

        CollectionAssert.AreEqual(new[] { code }, await Codes("isClosed=false&oldestFirst=true"));
        CollectionAssert.AreEqual(new[] { firstCode }, await Codes("isClosed=true&oldestFirst=true"));

        // Corregir o borrar el contacto no cambia el pedido ya hecho.
        using (var updated = await client.PutAsJsonAsync(new Uri($"accounts/me/contacts/{pedro}", UriKind.Relative), new { fullName = "Otro", nationalId = "90010154321", phone = "+5351111111" }))
        using (var deleted = await client.DeleteAsync(new Uri($"accounts/me/contacts/{pedro}", UriKind.Relative)))
        {
            Assert.AreEqual((HttpStatusCode.OK, HttpStatusCode.NoContent), (updated.StatusCode, deleted.StatusCode));
        }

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
        var contact = await ComgasApiFactory.NewContact(client);
        var cylinder = await ProductId(client, "cilindro-nuevo-10kg");

        using var tooMany = await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(contact, cylinder, 3));
        using var refill = await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(contact, await ProductId(client, "recarga-10kg"), 1));
        using var unknownContact = await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(Guid.CreateVersion7(), cylinder, 1));
        using var unknownPoint = await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(contact, cylinder, 1) with { PickupPointId = Guid.CreateVersion7() });
        using var withoutTerms = await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(contact, cylinder, 1) with { AcceptsTerms = false });
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        using var withoutToken = await client.PostAsJsonAsync(new Uri("orders", UriKind.Relative), Order(contact, cylinder, 1));

        Assert.AreEqual("CylinderLimitExceeded", (await Json(tooMany, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        Assert.AreEqual("RefillExceedsHeldCylinders", (await Json(refill, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        Assert.AreEqual(HttpStatusCode.NotFound, unknownContact.StatusCode);
        Assert.AreEqual("PickupPointNotFound", (await Json(unknownPoint, HttpStatusCode.NotFound)).GetProperty("code").GetString());
        Assert.AreEqual("Validation", (await Json(withoutTerms, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        Assert.AreEqual(HttpStatusCode.BadRequest, withoutToken.StatusCode);
    }

    internal static OrderForm Order(Guid contactId, Guid productId, int quantity) => new(
        contactId,
        Guid.Parse(CrucesPoint),
        [new OrderLineForm(productId, quantity)],
        new PayerForm("Ana Payer", "ana@example.com", null, "ES"),
        "es",
        true,
        Guid.CreateVersion7());

    private static ComgasDbContext Database()
    {
        var options = new DbContextOptionsBuilder<ComgasDbContext>();
        options.UseComgasMySql(HostDatabase.Value);
        return new ComgasDbContext(options.Options);
    }

    private static async Task<JsonElement> Options(HttpClient client) =>
        await Json(await client.GetAsync(new Uri("purchase-options", UriKind.Relative)), HttpStatusCode.OK);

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

    internal sealed record OrderForm(Guid ContactId, Guid PickupPointId, IReadOnlyList<OrderLineForm> Lines, PayerForm Payer, string LanguageCode, bool AcceptsTerms, Guid IdempotencyKey);

    internal sealed record OrderLineForm(Guid ProductId, int ItemsQuantity);

    internal sealed record PayerForm(string FullName, string Email, string? Phone, string CountryId);
}
