using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Comgas.Host.Tests;

/// <summary>Clientes y gestores en el panel.</summary>
[TestClass]
public sealed class TestPeopleApi
{
    [TestMethod]
    public async Task CustomersAreTheAccountsWithTheirContractsAndTheHoldersWithoutAccount()
    {
        // Con su propia base de datos: los demás tests crean cuentas y contratos a la vez.
        var database = HostDatabase.For("comgas_host_people");
        await HostAssembly.PrepareDatabase(database);
        await using var factory = new ComgasApiFactory(database);
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SampleOrders>().CreateAsync(null, CancellationToken.None);
        using var withContract = await factory.CreateCustomerClient();
        using var withoutContract = await factory.CreateCustomerClient(confirmed: false);
        var number = await Buy(withContract);
        using var manager = await SignedIn(factory, "Manager");

        async Task<JsonElement> Customers(string query) => await Json(await manager.GetAsync(Relative($"management/customers?{query}")), HttpStatusCode.OK);
        static string?[] Names(JsonElement page) => [.. page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("fullName").GetString())];

        var all = await Customers("pageSize=100");
        var items = all.GetProperty("items").EnumerateArray().ToList();
        Assert.AreEqual(items.Count, all.GetProperty("totalCount").GetInt32());
        var holders = items.Where(item => !item.GetProperty("hasAccount").GetBoolean()).ToList();
        Assert.IsTrue(holders.Count > 0, "Los contratos de ejemplo no tienen cuenta.");
        Assert.AreEqual(16, holders.Sum(item => item.GetProperty("contracts")[0].GetProperty("ordersQuantity").GetInt32()));
        Assert.AreEqual(12, holders.Sum(item => item.GetProperty("contracts")[0].GetProperty("openOrdersQuantity").GetInt32()));
        Assert.IsFalse(string.IsNullOrEmpty(holders[0].GetProperty("phone").GetString()));

        var account = (await Customers($"search=%20{number}%20")).GetProperty("items").EnumerateArray().Single();
        Assert.AreEqual("Lucía Rodríguez", account.GetProperty("fullName").GetString());
        Assert.IsTrue(account.GetProperty("hasAccount").GetBoolean());
        Assert.IsTrue(account.GetProperty("isEmailConfirmed").GetBoolean());
        Assert.AreEqual("+5351234567", account.GetProperty("phone").GetString(), "Sin teléfono en la cuenta, el de su contrato.");
        var contract = account.GetProperty("contracts").EnumerateArray().Single();
        Assert.AreEqual(number, contract.GetProperty("contractNumber").GetString());
        Assert.AreEqual("Active", contract.GetProperty("status").GetString());
        Assert.AreEqual(JsonValueKind.Null, contract.GetProperty("municipalityName").ValueKind);
        Assert.AreEqual(1, contract.GetProperty("ordersQuantity").GetInt32());

        var both = await Customers("search=Luc%C3%ADa");
        Assert.AreEqual(2, both.GetProperty("totalCount").GetInt32());
        var alone = both.GetProperty("items").EnumerateArray().Single(item => item.GetProperty("contracts").GetArrayLength() == 0);
        Assert.IsFalse(alone.GetProperty("isEmailConfirmed").GetBoolean());
        Assert.AreEqual(JsonValueKind.Null, alone.GetProperty("phone").ValueKind);

        CollectionAssert.AreEqual(new[] { "Lucía Rodríguez" }, Names(await Customers("search=51234567")), "Por el teléfono del contrato.");
        CollectionAssert.AreEqual(new[] { "María Pérez García" }, Names(await Customers("search=55000001")));
        var second = await Customers("pageSize=1&pageIndex=1");
        CollectionAssert.AreEqual(Names(all)[1..2], Names(second));
        Assert.AreEqual(items.Count, second.GetProperty("totalPages").GetInt32());
    }

    [TestMethod]
    public async Task OnlyAdministratorsSeeTheStaffAndCustomersSeeNobody()
    {
        await using var factory = new ComgasApiFactory();
        using var anonymous = factory.CreateHttpsClient();
        using var customer = await SignedIn(factory, "Customer");
        using var manager = await SignedIn(factory, "Manager");
        using var admin = await SignedIn(factory, "Administrator");
        await ComgasApiFactory.RefreshToken(admin);
        var email = $"gestor-{Guid.CreateVersion7():N}@comgas.example";
        await Json(await admin.PostAsJsonAsync(Relative("management/staff-members"), new { email, fullName = "Gestor Listado", role = "Manager", languageCode = "es" }), HttpStatusCode.Created);

        foreach (var path in new[] { "management/customers", "management/staff-members" })
        {
            Assert.AreEqual(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Relative(path))).StatusCode);
            Assert.AreEqual(HttpStatusCode.Forbidden, (await customer.GetAsync(Relative(path))).StatusCode);
        }

        Assert.AreEqual(HttpStatusCode.Forbidden, (await manager.GetAsync(Relative("management/staff-members"))).StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, (await admin.GetAsync(Relative("management/customers"))).StatusCode);
        Assert.AreEqual(HttpStatusCode.BadRequest, (await manager.GetAsync(Relative("management/customers?pageSize=101"))).StatusCode);

        var staff = await Json(await admin.GetAsync(Relative("management/staff-members")), HttpStatusCode.OK);
        var invited = staff.EnumerateArray().Single(item => item.GetProperty("email").GetString() == email);
        Assert.AreEqual("Gestor Listado", invited.GetProperty("fullName").GetString());
        Assert.AreEqual("Manager", invited.GetProperty("role").GetString());
        Assert.IsTrue(invited.GetProperty("isInvitationPending").GetBoolean());
        Assert.AreEqual(JsonValueKind.Null, invited.GetProperty("lastLoginAt").ValueKind);
        Assert.IsFalse(staff.EnumerateArray().Any(item => item.GetProperty("role").GetString() == "Customer"));
    }

    private static Uri Relative(string path) => new(path, UriKind.Relative);

    private static async Task<string> Buy(HttpClient client)
    {
        using var profile = await client.PutAsJsonAsync(Relative("accounts/me/profile"), new { fullName = "Lucía Rodríguez", phone = "+53 5 123 4567", countryId = "ES", languageCode = "es" });
        profile.EnsureSuccessStatusCode();
        var order = TestOrdersApi.Order(await ComgasApiFactory.NewContact(client), await TestOrdersApi.ProductId(client, "cilindro-nuevo-10kg"), 1);
        var placed = await Json(await client.PostAsJsonAsync(Relative("orders"), order), HttpStatusCode.Created);
        using var withoutPhone = await client.PutAsJsonAsync(Relative("accounts/me/profile"), new { fullName = "Lucía Rodríguez", phone = (string?)null, countryId = "ES", languageCode = "es" });
        withoutPhone.EnsureSuccessStatusCode();
        return placed.GetProperty("order").GetProperty("contract").GetProperty("contractNumber").GetString()!;
    }

    private static async Task<HttpClient> SignedIn(ComgasApiFactory factory, string role)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = true });
        using var signIn = await client.GetAsync(Relative($"probe/sign-in/{role}"));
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
