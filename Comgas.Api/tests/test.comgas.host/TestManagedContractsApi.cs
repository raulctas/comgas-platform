using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Comgas.Domain.Contracts;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Comgas.Host.Tests;

/// <summary>Contratos en el panel: gestores y administradores los corrigen, los suspenden y los reactivan.</summary>
[TestClass]
public sealed class TestManagedContractsApi
{
    [TestMethod]
    public async Task TheTeamCorrectsSuspendsAndReactivatesContracts()
    {
        // Con su propia base de datos: cambia contratos de ejemplo.
        var database = HostDatabase.For("comgas_host_contracts");
        await HostAssembly.PrepareDatabase(database);
        await using var factory = new ComgasApiFactory(database);
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SampleOrders>().CreateAsync(null, CancellationToken.None);
        using var anonymous = factory.CreateHttpsClient();
        using var customer = await SignedIn(factory, "Customer");
        using var manager = await SignedIn(factory, "Manager");
        using var admin = await SignedIn(factory, "Administrator");

        var customers = await Json(await manager.GetAsync(Relative("management/customers")), HttpStatusCode.OK);
        var number = customers.GetProperty("items").EnumerateArray().SelectMany(item => item.GetProperty("contracts").EnumerateArray())
            .First(item => item.GetProperty("openOrdersQuantity").GetInt32() > 0).GetProperty("contractNumber").GetString()!;
        var unknown = ContractNumber.Create(2020, 1).Value;
        var path = Relative($"management/contracts/{number}");
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(path)).StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, (await customer.GetAsync(path)).StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, (await manager.GetAsync(Relative("management/contracts/no-existe"))).StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, (await manager.GetAsync(Relative($"management/contracts/{unknown}"))).StatusCode);

        var contract = await Json(await manager.GetAsync(path), HttpStatusCode.OK);
        Assert.AreEqual("Active", contract.GetProperty("status").GetString());
        Assert.AreEqual(11, contract.GetProperty("nationalId").GetString()!.Length);
        Assert.IsTrue(contract.GetProperty("ordersQuantity").GetInt32() >= contract.GetProperty("openOrdersQuantity").GetInt32());
        Assert.IsTrue(contract.GetProperty("openOrdersQuantity").GetInt32() > 0);
        Assert.AreEqual(0, contract.GetProperty("changes").GetArrayLength());

        // El gestor corrige; la ficha antigua ya no vale.
        var corrected = await Json(await manager.PutAsJsonAsync(path, Form(contract, "+53 5 999 9999")), HttpStatusCode.OK);
        Assert.AreEqual("+5359999999", corrected.GetProperty("phone").GetString());
        var change = corrected.GetProperty("changes").EnumerateArray().Single();
        CollectionAssert.AreEqual(new[] { "Phone" }, change.GetProperty("changedFields").EnumerateArray().Select(item => item.GetString()).ToArray());
        Assert.AreEqual("Lo pidió por teléfono", change.GetProperty("note").GetString());
        Assert.AreEqual(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(path, Form(contract, "+53 5 111 1111"))).StatusCode);

        // Suspender y reactivar lo hacen los dos.
        var suspended = await Json(await ChangeStatus(manager, corrected, "Suspended", "Datos falsos"), HttpStatusCode.OK);
        Assert.AreEqual("Suspended", suspended.GetProperty("status").GetString());
        var active = await Json(await ChangeStatus(admin, suspended, "Active", "Aclarado"), HttpStatusCode.OK);
        CollectionAssert.AreEqual(new[] { "Aclarado", "Datos falsos", "Lo pidió por teléfono" }, active.GetProperty("changes").EnumerateArray().Select(item => item.GetProperty("note").GetString()).ToArray());
        Assert.AreEqual("Active", active.GetProperty("changes")[0].GetProperty("statusTo").GetString());

        // Lo que no se acepta.
        Assert.AreEqual(HttpStatusCode.Forbidden, (await ChangeStatus(customer, active, "Suspended", "No")).StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, (await manager.PutAsJsonAsync(Relative("management/contracts/no-existe"), Form(active, "+5359999999"))).StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, (await manager.PutAsJsonAsync(Relative($"management/contracts/{unknown}"), Form(active, "+5359999999"))).StatusCode);
        Assert.AreEqual(HttpStatusCode.BadRequest, (await ChangeStatus(admin, active, "Terminated", "Baja")).StatusCode);
        Assert.AreEqual(HttpStatusCode.BadRequest, (await ChangeStatus(admin, active, "Suspended", string.Empty)).StatusCode);
        Assert.AreEqual(HttpStatusCode.BadRequest, (await manager.PutAsJsonAsync(path, Form(active, "+5359999999", note: string.Empty))).StatusCode);
        using var badPhone = await manager.PutAsJsonAsync(path, Form(active, "12345"));
        StringAssert.Contains(await badPhone.Content.ReadAsStringAsync(), "InvalidPhoneNumber");
        using var withoutService = await manager.PutAsJsonAsync(path, Form(active, "+5359999999", CubaDivision.MunicipalityId(1, 1)));
        StringAssert.Contains(await withoutService.Content.ReadAsStringAsync(), "MunicipalityNotActive");

        // Solo hacen falta el nombre y el correo.
        var minimal = await Json(await manager.PutAsJsonAsync(path, new { holderFullName = "María Pérez", email = "maria@example.com", languageCode = "es", note = "Sin domicilio", rowVersion = active.GetProperty("rowVersion").GetInt32() }), HttpStatusCode.OK);
        Assert.AreEqual(JsonValueKind.Null, minimal.GetProperty("municipalityId").ValueKind);
        Assert.AreEqual(JsonValueKind.Null, minimal.GetProperty("provinceName").ValueKind);
        active = await Json(await manager.PutAsJsonAsync(path, Form(active, "+53 5 333 3333", rowVersion: minimal.GetProperty("rowVersion").GetInt32())), HttpStatusCode.OK);

        // Si su municipio se queda sin servicio, se puede corregir lo demás.
        var municipalityId = active.GetProperty("municipalityId").GetGuid();
        await Json(await admin.PutAsJsonAsync(Relative($"management/municipalities/{municipalityId}/coverage"), new { isActive = false }), HttpStatusCode.OK);
        await Json(await manager.PutAsJsonAsync(path, Form(active, "+53 5 222 2222")), HttpStatusCode.OK);
    }

    private static object Form(JsonElement contract, string phone, Guid? municipalityId = null, string note = "Lo pidió por teléfono", int? rowVersion = null) => new
    {
        holderFullName = contract.GetProperty("holderFullName").GetString(),
        nationalId = contract.GetProperty("nationalId").GetString(),
        phone,
        email = contract.GetProperty("email").GetString(),
        municipalityId = municipalityId ?? contract.GetProperty("municipalityId").GetGuid(),
        address = contract.GetProperty("address").GetString(),
        languageCode = contract.GetProperty("languageCode").GetString(),
        note,
        rowVersion = rowVersion ?? contract.GetProperty("rowVersion").GetInt32(),
    };

    private static Task<HttpResponseMessage> ChangeStatus(HttpClient client, JsonElement contract, string targetStatus, string reason) =>
        client.PostAsJsonAsync(
            Relative($"management/contracts/{contract.GetProperty("contractNumber").GetString()}/status-changes"),
            new { targetStatus, reason, rowVersion = contract.GetProperty("rowVersion").GetInt32() });

    private static Uri Relative(string path) => new(path, UriKind.Relative);

    private static async Task<HttpClient> SignedIn(ComgasApiFactory factory, string role)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = true });
        using var signIn = await client.GetAsync(Relative($"probe/sign-in/{role}{(role == "Manager" ? "?pickupPointId=0193e2c0-0003-7000-8000-000000000004" : null)}"));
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
