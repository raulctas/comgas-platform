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
        using var manager = await SignedIn(factory, "Administrator");

        async Task<JsonElement> Customers(string query) => await Json(await manager.GetAsync(Relative($"management/customers?{query}")), HttpStatusCode.OK);
        static string?[] Names(JsonElement page) => [.. page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("fullName").GetString())];

        var all = await Customers("pageSize=100");
        var items = all.GetProperty("items").EnumerateArray().ToList();
        Assert.AreEqual(items.Count, all.GetProperty("totalCount").GetInt32());
        var holders = items.Where(item => Status(item) == "WithoutAccount").ToList();
        Assert.IsTrue(holders.Count > 0, "Los contratos de ejemplo no tienen cuenta.");
        Assert.AreEqual(16, holders.Sum(item => item.GetProperty("contracts")[0].GetProperty("ordersQuantity").GetInt32()));
        Assert.AreEqual(12, holders.Sum(item => item.GetProperty("contracts")[0].GetProperty("openOrdersQuantity").GetInt32()));
        Assert.IsFalse(string.IsNullOrEmpty(holders[0].GetProperty("phone").GetString()));

        var account = (await Customers($"search=%20{number}%20")).GetProperty("items").EnumerateArray().Single();
        Assert.AreEqual("Lucía Rodríguez", account.GetProperty("fullName").GetString());
        Assert.AreEqual("Active", Status(account));
        Assert.AreEqual("ES", account.GetProperty("countryId").GetString());
        Assert.AreEqual("+5351234567", account.GetProperty("phone").GetString(), "Sin teléfono en la cuenta, el de su contrato.");
        var contract = account.GetProperty("contracts").EnumerateArray().Single();
        Assert.AreEqual(number, contract.GetProperty("contractNumber").GetString());
        Assert.AreEqual("Active", contract.GetProperty("status").GetString());
        Assert.AreEqual(JsonValueKind.Null, contract.GetProperty("municipalityName").ValueKind);
        Assert.AreEqual(1, contract.GetProperty("ordersQuantity").GetInt32());

        var both = await Customers("search=Luc%C3%ADa");
        Assert.AreEqual(2, both.GetProperty("totalCount").GetInt32());
        var alone = both.GetProperty("items").EnumerateArray().Single(item => item.GetProperty("contracts").GetArrayLength() == 0);
        Assert.AreEqual("Unconfirmed", Status(alone));
        Assert.AreEqual(JsonValueKind.Null, alone.GetProperty("phone").ValueKind);

        CollectionAssert.AreEqual(new[] { "Lucía Rodríguez" }, Names(await Customers("search=51234567")), "Por el teléfono del contrato.");
        CollectionAssert.AreEqual(new[] { "María Pérez García" }, Names(await Customers("search=55000001")));
        foreach (var status in new[] { "Active", "Unconfirmed", "WithoutAccount" })
        {
            var filtered = (await Customers($"status={status}&pageSize=100")).GetProperty("items").EnumerateArray().ToList();
            Assert.AreEqual(items.Count(item => Status(item) == status), filtered.Count, status);
            Assert.IsTrue(filtered.Count > 0 && filtered.All(item => Status(item) == status), status);
        }

        Assert.AreEqual(0, (await Customers("status=Blocked")).GetProperty("totalCount").GetInt32());
        Assert.AreEqual(0, (await Customers("status=Invited")).GetProperty("totalCount").GetInt32());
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
        await Json(await admin.PostAsJsonAsync(Relative("management/staff-members"), new { email, fullName = "Gestor Listado", role = "Manager", languageCode = "es", pickupPointIds = new[] { "0193e2c0-0003-7000-8000-000000000004" } }), HttpStatusCode.Created);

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
        var point = invited.GetProperty("pickupPoints").EnumerateArray().Single();
        Assert.AreEqual("0193e2c0-0003-7000-8000-000000000004", point.GetProperty("pickupPointId").GetString());
        Assert.IsFalse(string.IsNullOrEmpty(point.GetProperty("name").GetString()));
        Assert.AreEqual(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Relative("management/staff-members"), new { email, fullName = "Sin punto", role = "Manager" })).StatusCode);
        Assert.AreEqual(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Relative("management/staff-members"), new { email, fullName = "Sin punto", role = "Manager", pickupPointIds = (string[]?)null })).StatusCode);
        Assert.AreEqual(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Relative("management/staff-members"), new { email, fullName = "Cliente", role = "Customer" })).StatusCode);
        Assert.IsTrue(invited.GetProperty("isInvitationPending").GetBoolean());
        Assert.AreEqual(JsonValueKind.Null, invited.GetProperty("lastLoginAt").ValueKind);
        Assert.IsFalse(staff.EnumerateArray().Any(item => item.GetProperty("role").GetString() == "Customer"));
    }

    [TestMethod]
    public async Task AnAdministratorManagesACustomerFromTheInvitationToTheDeletion()
    {
        await using var factory = new ComgasApiFactory();
        using var admin = await SignedIn(factory, "Administrator");
        await ComgasApiFactory.RefreshToken(admin);
        var email = $"cliente-{Guid.CreateVersion7():N}@correo.example";
        var form = new { email, fullName = "Rosa Gil", phone = "+34 600 000 001", countryId = "ES", languageCode = "es" };
        async Task<JsonElement> Customer(string address) =>
            (await Json(await admin.GetAsync(Relative($"management/customers?search={address}")), HttpStatusCode.OK)).GetProperty("items").EnumerateArray().Single();
        async Task<int> Total(string address) => (await Json(await admin.GetAsync(Relative($"management/customers?search={address}")), HttpStatusCode.OK)).GetProperty("totalCount").GetInt32();

        var id = (await Json(await admin.PostAsJsonAsync(Relative("management/customers"), form), HttpStatusCode.Created)).GetProperty("userId").GetGuid();
        var path = $"management/customers/{id}";
        Assert.AreEqual("Invited", Status(await Customer(email)));
        await Code(await admin.PostAsJsonAsync(Relative("management/customers"), form), HttpStatusCode.Conflict, "Duplicated");
        Assert.AreEqual(HttpStatusCode.NoContent, (await admin.PostAsync(Relative($"{path}/invitations"), null)).StatusCode);

        var newEmail = $"rosa-{Guid.CreateVersion7():N}@correo.example";
        Assert.AreEqual(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync(Relative(path), form with { email = newEmail, fullName = "Rosa Gil Soto" })).StatusCode);
        Assert.AreEqual("Rosa Gil Soto", (await Customer(newEmail)).GetProperty("fullName").GetString());

        Assert.AreEqual(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync(Relative($"{path}/access"), new { isActive = false })).StatusCode);
        Assert.AreEqual("Blocked", Status(await Customer(newEmail)));
        Assert.AreEqual(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync(Relative($"{path}/access"), new { isActive = true })).StatusCode);

        // Sus rutas no valen para el equipo, ni al revés.
        Assert.AreEqual(HttpStatusCode.NotFound, (await admin.DeleteAsync(Relative($"management/staff-members/{id}"))).StatusCode);
        Assert.AreEqual(HttpStatusCode.NoContent, (await admin.DeleteAsync(Relative(path))).StatusCode);
        Assert.AreEqual(0, await Total(newEmail));
        Assert.AreEqual(HttpStatusCode.NotFound, (await admin.DeleteAsync(Relative(path))).StatusCode);
        await Json(await admin.PostAsJsonAsync(Relative("management/customers"), form with { email = newEmail }), HttpStatusCode.Created);
    }

    [TestMethod]
    public async Task ACustomerWithOpenOrdersIsNotDeletedAndTheClosedOnesAreKept()
    {
        await using var factory = new ComgasApiFactory();
        using var admin = await SignedIn(factory, "Administrator");
        await ComgasApiFactory.RefreshToken(admin);

        // Sin confirmar: se confirma a mano y compra.
        using var customer = await factory.CreateCustomerClient(confirmed: false);
        var me = await Json(await customer.GetAsync(Relative("accounts/me")), HttpStatusCode.OK);
        var path = $"management/customers/{me.GetProperty("userId").GetGuid()}";
        Assert.AreEqual(HttpStatusCode.NoContent, (await admin.PostAsync(Relative($"{path}/email-confirmation"), null)).StatusCode);
        await Code(await admin.PostAsync(Relative($"{path}/invitations"), null), HttpStatusCode.Conflict, "InvitationAlreadyAccepted");
        var number = await Buy(customer);
        await Code(await admin.DeleteAsync(Relative(path)), HttpStatusCode.Conflict, "CustomerHasPendingOrders");

        var order = (await Json(await admin.GetAsync(Relative($"management/orders?search={number}")), HttpStatusCode.OK)).GetProperty("items")[0];
        var code = order.GetProperty("reservationCode").GetString();
        var detail = await Json(await admin.GetAsync(Relative($"management/orders/{code}")), HttpStatusCode.OK);
        await Json(await admin.PostAsJsonAsync(Relative($"management/orders/{code}/cancellations"), new { reason = "Se arrepintió", rowVersion = detail.GetProperty("rowVersion").GetInt32() }), HttpStatusCode.OK);

        Assert.AreEqual(HttpStatusCode.NoContent, (await admin.DeleteAsync(Relative(path))).StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await customer.GetAsync(Relative("accounts/me"))).StatusCode);
        await Json(await admin.GetAsync(Relative($"management/orders/{code}")), HttpStatusCode.OK);
        var contract = await Json(await admin.GetAsync(Relative($"management/contracts/{number}")), HttpStatusCode.OK);
        Assert.AreEqual("Terminated", contract.GetProperty("status").GetString());

        // Sin pedidos, el contrato no se crea: se va la cuenta con sus personas.
        using var another = await factory.CreateCustomerClient();
        await ComgasApiFactory.NewContact(another);
        var other = (await Json(await another.GetAsync(Relative("accounts/me")), HttpStatusCode.OK)).GetProperty("userId").GetGuid();
        Assert.AreEqual(HttpStatusCode.NoContent, (await admin.DeleteAsync(Relative($"management/customers/{other}"))).StatusCode);
    }

    [TestMethod]
    public async Task AnAdministratorManagesTheStaffAndAManagerManagesNobody()
    {
        await using var factory = new ComgasApiFactory();
        using var admin = await SignedIn(factory, "Administrator");
        await ComgasApiFactory.RefreshToken(admin);
        using var manager = await SignedIn(factory, "Manager");
        await ComgasApiFactory.RefreshToken(manager);
        var email = $"gestor-{Guid.CreateVersion7():N}@comgas.example";
        var id = (await Json(await admin.PostAsJsonAsync(Relative("management/staff-members"), new { email, fullName = "Gestor Dos", role = "Manager", languageCode = "es", pickupPointIds = new[] { "0193e2c0-0003-7000-8000-000000000004" } }), HttpStatusCode.Created)).GetProperty("userId").GetGuid();
        var path = $"management/staff-members/{id}";
        async Task<JsonElement?> Member()
        {
            var staff = await Json(await admin.GetAsync(Relative("management/staff-members")), HttpStatusCode.OK);
            return staff.EnumerateArray().Where(item => item.GetProperty("userId").GetGuid() == id).Cast<JsonElement?>().SingleOrDefault();
        }

        var data = new { email, fullName = "Gestora Dos", role = "Administrator" };
        foreach (var kind in new[] { "customers", "staff-members" })
        {
            var forbidden = $"management/{kind}/{id}";
            Assert.AreEqual(HttpStatusCode.Forbidden, (await manager.PostAsJsonAsync(Relative($"management/{kind}"), new { })).StatusCode);
            Assert.AreEqual(HttpStatusCode.Forbidden, (await manager.PutAsJsonAsync(Relative(forbidden), new { })).StatusCode);
            Assert.AreEqual(HttpStatusCode.Forbidden, (await manager.PutAsJsonAsync(Relative($"{forbidden}/access"), new { isActive = false })).StatusCode);
            Assert.AreEqual(HttpStatusCode.Forbidden, (await manager.PostAsync(Relative($"{forbidden}/invitations"), null)).StatusCode);
            Assert.AreEqual(HttpStatusCode.Forbidden, (await manager.DeleteAsync(Relative(forbidden))).StatusCode);
        }

        Assert.AreEqual(HttpStatusCode.Forbidden, (await manager.PostAsync(Relative($"management/customers/{id}/email-confirmation"), null)).StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, (await manager.DeleteAsync(Relative($"{path}/two-factor"))).StatusCode);

        Assert.AreEqual(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync(Relative(path), data)).StatusCode);
        Assert.AreEqual("Administrator", (await Member())!.Value.GetProperty("role").GetString());
        Assert.AreEqual(0, (await Member())!.Value.GetProperty("pickupPoints").GetArrayLength(), "Solo los gestores tienen puntos.");
        Assert.AreEqual(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync(Relative(path), new { email, fullName = "Directora", role = "AdministrativeDirector" })).StatusCode);
        Assert.AreEqual("AdministrativeDirector", (await Member())!.Value.GetProperty("role").GetString());
        Assert.AreEqual(HttpStatusCode.NoContent, (await admin.PostAsync(Relative($"{path}/invitations"), null)).StatusCode);
        Assert.AreEqual(HttpStatusCode.NoContent, (await admin.DeleteAsync(Relative($"{path}/two-factor"))).StatusCode);
        Assert.AreEqual(HttpStatusCode.NoContent, (await admin.DeleteAsync(Relative(path))).StatusCode);
        Assert.IsNull(await Member());
    }

    private static string? Status(JsonElement customer) => customer.GetProperty("status").GetString();

    private static async Task Code(HttpResponseMessage response, HttpStatusCode expected, string code)
    {
        var body = (await Json(response, expected)).GetRawText();
        StringAssert.Contains(body, $"\"{code}\"");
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

    internal static async Task<HttpClient> SignedIn(ComgasApiFactory factory, string role)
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
