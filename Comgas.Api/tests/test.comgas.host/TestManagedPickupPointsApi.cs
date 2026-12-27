using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Comgas.Host.Tests;

/// <summary>Puntos de entrega en el panel: el administrador los corrige, los abre y los cierra.</summary>
[TestClass]
public sealed class TestManagedPickupPointsApi
{
    private static readonly object[] Monday = [new { weekDay = "Monday", opensAt = "09:00", closesAt = "13:30" }];

    [TestMethod]
    public async Task TheAdministratorCorrectsClosesAndOpensPickupPoints()
    {
        // Con su propia base de datos: los demás tests cuentan con los puntos de arranque.
        var database = HostDatabase.For("comgas_host_points");
        await HostAssembly.PrepareDatabase(database);
        await using var factory = new ComgasApiFactory(database);
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SampleOrders>().CreateAsync(null, CancellationToken.None);
        using var admin = await SignedIn(factory, "Administrator");
        using var visitor = factory.CreateHttpsClient();

        async Task<List<JsonElement>> Points() => [.. (await Json(await admin.GetAsync(Relative("management/pickup-points")), HttpStatusCode.OK)).EnumerateArray()];
        async Task<List<JsonElement>> OnTheWeb(Guid municipalityId) =>
            [.. (await Json(await visitor.GetAsync(Relative($"pickup-points?municipalityId={municipalityId}")), HttpStatusCode.OK)).EnumerateArray()];

        var points = await Points();
        Assert.AreEqual(12, points.Sum(item => item.GetProperty("openOrdersQuantity").GetInt32()));
        var point = points.Single(item => item.GetProperty("code").GetString() == "CFG-LAJ");
        var municipalityId = point.GetProperty("municipalityId").GetGuid();
        var products = point.GetProperty("availableProductIds").EnumerateArray().Select(item => item.GetGuid()).ToArray();
        Assert.IsTrue(point.GetProperty("isProvisional").GetBoolean());

        // Solo cambia el horario, que está en otra tabla: la versión sube igual.
        var hours = await Json(await Update(admin, point, Form(point, products, point.GetProperty("address").GetString()!, true)), HttpStatusCode.OK);
        Assert.AreEqual(point.GetProperty("rowVersion").GetInt32() + 1, hours.GetProperty("rowVersion").GetInt32());
        Assert.AreEqual(HttpStatusCode.Conflict, (await Update(admin, point, Form(point, products, "Otra dirección", true))).StatusCode, "Otra persona lo cambió antes.");

        var confirmed = await Json(await Update(admin, hours, Form(hours, products[..1], "Calle Real # 12", true)), HttpStatusCode.OK);
        var shown = (await OnTheWeb(municipalityId)).Single();
        Assert.AreEqual("Calle Real # 12", shown.GetProperty("address").GetString());
        Assert.AreEqual("+53 43 123456", shown.GetProperty("phone").GetString());
        Assert.IsFalse(shown.GetProperty("isProvisional").GetBoolean());
        Assert.AreEqual(1, shown.GetProperty("availableProductIds").GetArrayLength());
        var day = shown.GetProperty("openingHours").EnumerateArray().Single();
        Assert.AreEqual("Monday 09:00 13:30", $"{day.GetProperty("weekDay").GetString()} {day.GetProperty("opensAt").GetString()} {day.GetProperty("closesAt").GetString()}");

        var closed = await Json(await Update(admin, confirmed, Form(confirmed, products, "Calle Real # 12", false)), HttpStatusCode.OK);
        Assert.IsFalse(closed.GetProperty("isActive").GetBoolean());
        Assert.AreEqual(0, (await OnTheWeb(municipalityId)).Count);

        // Aunque su único punto esté cerrado, el municipio tiene servicio y admite otro.
        var served = (await Json(await admin.GetAsync(Relative("management/municipalities")), HttpStatusCode.OK)).EnumerateArray().ToList();
        Assert.AreEqual(168, served.Count);
        var lajas = served.Single(item => item.GetProperty("municipalityId").GetGuid() == municipalityId);
        Assert.IsTrue(lajas.GetProperty("isActive").GetBoolean());
        Assert.AreEqual(0, lajas.GetProperty("openPickupPointsQuantity").GetInt32());
        foreach (var code in new[] { "CIE-LAJ", "CIE-LAJ-2" })
        {
            var created = await Json(await admin.PostAsJsonAsync(Relative("management/pickup-points"), NewPoint(municipalityId, products)), HttpStatusCode.Created);
            Assert.AreEqual(code, created.GetProperty("code").GetString());
            Assert.IsTrue(created.GetProperty("isActive").GetBoolean());
        }

        Assert.AreEqual(2, (await OnTheWeb(municipalityId)).Count);
        Assert.AreEqual("CIE-LAJ-2", (await Points())[^1].GetProperty("code").GetString(), "Los nuevos, al final.");

        // Sin servicio, sus puntos abiertos dejan de salir; al devolverlo, vuelven.
        async Task<JsonElement> Coverage(Guid id, bool isActive) =>
            await Json(await admin.PutAsJsonAsync(Relative($"management/municipalities/{id}/coverage"), new { isActive }), HttpStatusCode.OK);

        var stopped = await Coverage(municipalityId, false);
        Assert.IsFalse(stopped.GetProperty("isActive").GetBoolean());
        Assert.AreEqual(2, stopped.GetProperty("openPickupPointsQuantity").GetInt32());
        Assert.AreEqual(0, (await OnTheWeb(municipalityId)).Count);
        Assert.IsFalse((await Points())[^1].GetProperty("isMunicipalityActive").GetBoolean());
        Assert.IsTrue((await Coverage(municipalityId, true)).GetProperty("isActive").GetBoolean());
        Assert.AreEqual(2, (await OnTheWeb(municipalityId)).Count);

        // Un municipio nuevo: con el servicio ya admite un punto.
        var newMunicipality = CubaDivision.MunicipalityId(1, 1);
        Assert.AreEqual(0, (await Coverage(newMunicipality, true)).GetProperty("contractsQuantity").GetInt32());
        await Json(await admin.PostAsJsonAsync(Relative("management/pickup-points"), NewPoint(newMunicipality, products)), HttpStatusCode.Created);
        Assert.AreEqual(1, (await OnTheWeb(newMunicipality)).Count);
    }

    [TestMethod]
    public async Task OnlyAdministratorsManagePickupPointsAndTheDataIsChecked()
    {
        await using var factory = new ComgasApiFactory();
        using var anonymous = factory.CreateHttpsClient();
        using var manager = await SignedIn(factory, "Manager");
        using var admin = await SignedIn(factory, "Administrator");
        foreach (var path in new[] { "management/pickup-points", "management/municipalities" })
        {
            Assert.AreEqual(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Relative(path))).StatusCode);
        }

        Assert.AreEqual(HttpStatusCode.Forbidden, (await manager.GetAsync(Relative("management/municipalities"))).StatusCode);

        async Task<HttpStatusCode> Coverage(HttpClient client, Guid id, object body) =>
            (await client.PutAsJsonAsync(Relative($"management/municipalities/{id}/coverage"), body)).StatusCode;
        Assert.AreEqual(HttpStatusCode.Forbidden, await Coverage(manager, CubaDivision.MunicipalityId(1, 1), new { isActive = true }));
        Assert.AreEqual(HttpStatusCode.BadRequest, await Coverage(admin, CubaDivision.MunicipalityId(1, 1), new { }));
        Assert.AreEqual(HttpStatusCode.NotFound, await Coverage(admin, Guid.CreateVersion7(), new { isActive = true }));

        var points = await Json(await admin.GetAsync(Relative("management/pickup-points")), HttpStatusCode.OK);
        var point = points.EnumerateArray().First();
        var products = point.GetProperty("availableProductIds").EnumerateArray().Select(item => item.GetGuid()).ToArray();
        var served = point.GetProperty("municipalityId").GetGuid();
        async Task<HttpStatusCode> Create(HttpClient client, object form) => (await client.PostAsJsonAsync(Relative("management/pickup-points"), form)).StatusCode;

        Assert.AreEqual(HttpStatusCode.Forbidden, await Create(manager, NewPoint(served, products)));
        Assert.AreEqual(HttpStatusCode.Forbidden, (await Update(manager, point, Form(point, products, "Calle Real # 12", true))).StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, await Create(admin, NewPoint(Guid.CreateVersion7(), products)));
        Assert.AreEqual(HttpStatusCode.NotFound, await Create(admin, NewPoint(served, [Guid.CreateVersion7()])));
        Assert.AreEqual(HttpStatusCode.BadRequest, await Create(admin, NewPoint(served, [])));
        Assert.AreEqual(HttpStatusCode.BadRequest, await Create(admin, NewPoint(served, products, phone: "llámame")));
        Assert.AreEqual(HttpStatusCode.BadRequest, await Create(admin, NewPoint(served, products, [])));
        Assert.AreEqual(HttpStatusCode.BadRequest, await Create(admin, NewPoint(served, products, [new { weekDay = "Monday", opensAt = "9", closesAt = "13:00" }])));
        Assert.AreEqual(HttpStatusCode.BadRequest, await Create(admin, NewPoint(served, products, [new { weekDay = "Monday", opensAt = "09:00", closesAt = "25:00" }])));
        using var reversed = await admin.PostAsJsonAsync(Relative("management/pickup-points"), NewPoint(served, products, [new { weekDay = "Monday", opensAt = "16:00", closesAt = "08:00" }]));
        StringAssert.Contains(await reversed.Content.ReadAsStringAsync(), "InvalidOpeningHours");
        using var withoutService = await admin.PostAsJsonAsync(Relative("management/pickup-points"), NewPoint(CubaDivision.MunicipalityId(1, 1), products));
        StringAssert.Contains(await withoutService.Content.ReadAsStringAsync(), "MunicipalityNotActive");
    }

    private static object Form(JsonElement point, Guid[] products, string address, bool isActive) => new
    {
        name = point.GetProperty("name").GetString(),
        address,
        phone = "+53 43 123456",
        openingHours = Monday,
        availableProductIds = products,
        isProvisional = false,
        isActive,
        rowVersion = point.GetProperty("rowVersion").GetInt32(),
    };

    private static object NewPoint(Guid municipalityId, Guid[] products, object[]? hours = null, string? phone = null) => new
    {
        municipalityId,
        name = "COMGAS nuevo",
        address = "Calle Nueva # 1",
        phone,
        openingHours = hours ?? Monday,
        availableProductIds = products,
        isProvisional = false,
    };

    private static Task<HttpResponseMessage> Update(HttpClient client, JsonElement point, object form) =>
        client.PutAsJsonAsync(Relative($"management/pickup-points/{point.GetProperty("pickupPointId").GetGuid()}"), form);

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
