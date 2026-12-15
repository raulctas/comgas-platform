using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Comgas.Domain.Contracts;
using Comgas.Infrastructure.Persistence;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Comgas.Host.Tests;

/// <summary>HU-03 (contratar como familia), HU-04 (contratar como negocio) y HU-05 (comprobar el contrato antes de comprar).</summary>
[TestClass]
public sealed class TestContractsApi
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
    public async Task AFamilyContractsAndCanThenBuy()
    {
        using var client = await WithToken();
        var form = Form(Guid.CreateVersion7());

        using var created = await client.PostAsJsonAsync(new Uri("contracts", UriKind.Relative), form);
        using var repeated = await client.PostAsJsonAsync(new Uri("contracts", UriKind.Relative), form);
        var first = await Json(created, HttpStatusCode.Created);
        var second = await Json(repeated, HttpStatusCode.Created);
        var number = first.GetProperty("contractNumber").GetString()!;
        var options = await Json(await client.GetAsync(new Uri($"contracts/{number}/purchase-options", UriKind.Relative)), HttpStatusCode.OK);

        StringAssert.Matches(number, new(@"^CG-\d{4}-\d{6}-\d$"));
        Assert.AreEqual(number, second.GetProperty("contractNumber").GetString());
        Assert.AreEqual("M. Pérez G.", first.GetProperty("holderMaskedName").GetString());
        Assert.AreEqual("Cruces", first.GetProperty("municipalityName").GetString());
        Assert.AreEqual("Family", options.GetProperty("segment").GetString());
        Assert.AreEqual("Cienfuegos", options.GetProperty("provinceName").GetString());
        Assert.AreEqual("0193e2c0-0003-7000-8000-000000000004", options.GetProperty("suggestedPickupPointId").GetString());
        CollectionAssert.AreEqual(new[] { 2, 0, 10 }, options.GetProperty("options").EnumerateArray().Select(option => option.GetProperty("maxItemsQuantity").GetInt32()).ToArray());
        var raw = options.GetRawText();
        Assert.IsFalse(raw.Contains("85010112345", StringComparison.Ordinal) || raw.Contains("maria@", StringComparison.Ordinal) || raw.Contains("Calle", StringComparison.Ordinal));
        await using var database = Database();
        Assert.AreEqual(2, await database.Set<Comgas.Domain.Emails.OutboxEmail>().CountAsync(email => email.TemplateData.Contains(number)));
    }

    [TestMethod]
    public async Task ABusinessNeedsItsNameAndType()
    {
        using var client = await WithToken();

        using var withoutName = await client.PostAsJsonAsync(new Uri("contracts", UriKind.Relative), Form(Guid.CreateVersion7()) with { Segment = "Business", BusinessType = "Restaurant" });
        using var business = await client.PostAsJsonAsync(new Uri("contracts", UriKind.Relative), Form(Guid.CreateVersion7()) with { Segment = "Business", BusinessType = "Restaurant", BusinessName = "Paladar El Sol" });

        Assert.AreEqual("ContractBusinessDataRequired", (await Json(withoutName, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        Assert.AreEqual(HttpStatusCode.Created, business.StatusCode);
    }

    [TestMethod]
    public async Task WrongFormsAreRejected()
    {
        using var client = await WithToken();

        using var invalid = await client.PostAsJsonAsync(new Uri("contracts", UriKind.Relative), Form(Guid.CreateVersion7()) with { NationalId = "123", Email = "no" });
        using var noService = await client.PostAsJsonAsync(new Uri("contracts", UriKind.Relative), Form(Guid.CreateVersion7()) with { MunicipalityId = CubaDivision.MunicipalityId(16, 1) });
        using var unknownMunicipality = await client.PostAsJsonAsync(new Uri("contracts", UriKind.Relative), Form(Guid.CreateVersion7()) with { MunicipalityId = Guid.CreateVersion7() });
        using var anonymous = Factory.CreateHttpsClient();
        using var withoutToken = await anonymous.PostAsJsonAsync(new Uri("contracts", UriKind.Relative), Form(Guid.CreateVersion7()));

        var validation = await Json(invalid, HttpStatusCode.BadRequest);
        Assert.AreEqual("Validation", validation.GetProperty("code").GetString());
        var errors = validation.GetProperty("errors");
        Assert.IsTrue(errors.TryGetProperty("NationalId", out _) || errors.TryGetProperty("nationalId", out _), errors.GetRawText());
        Assert.AreEqual("MunicipalityNotActive", (await Json(noService, HttpStatusCode.BadRequest)).GetProperty("code").GetString());
        Assert.AreEqual(HttpStatusCode.NotFound, unknownMunicipality.StatusCode);
        Assert.AreEqual(HttpStatusCode.BadRequest, withoutToken.StatusCode);
    }

    [TestMethod]
    public async Task OnlyActiveContractsCanBuy()
    {
        using var client = await WithToken();
        var created = await Json(await client.PostAsJsonAsync(new Uri("contracts", UriKind.Relative), Form(Guid.CreateVersion7())), HttpStatusCode.Created);
        var number = created.GetProperty("contractNumber").GetString()!;
        await using (var database = Database())
        {
            var contract = await database.Set<Contract>().SingleAsync(saved => saved.Number == ContractNumber.Parse(number));
            contract.ChangeStatus(ContractStatus.Suspended);
            await database.SaveChangesAsync();
        }

        using var suspended = await client.GetAsync(new Uri($"contracts/{number}/purchase-options", UriKind.Relative));
        var wrongDigit = (number[^1] - '0' + 1) % 10;
        using var mistyped = await client.GetAsync(new Uri($"contracts/{number[..^1]}{wrongDigit}/purchase-options", UriKind.Relative));

        Assert.AreEqual("ContractNotActive", (await Json(suspended, HttpStatusCode.Conflict)).GetProperty("code").GetString());
        Assert.AreEqual("ContractNotFound", (await Json(mistyped, HttpStatusCode.NotFound)).GetProperty("code").GetString());
    }

    private static ContractForm Form(Guid key) => new(
        "Family", null, null, null, "María Pérez García", "85010112345", "+53 5 123 4567", "maria@example.com",
        CubaDivision.MunicipalityId(6, 4), "Calle 1 # 23", "es", true, true, null, key);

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

    private static ComgasDbContext Database()
    {
        var options = new DbContextOptionsBuilder<ComgasDbContext>();
        options.UseComgasMySql(HostDatabase.Value);
        return new ComgasDbContext(options.Options);
    }

    private sealed record ContractForm(
        string Segment,
        string? BusinessType,
        string? BusinessName,
        string? TaxId,
        string HolderFullName,
        string NationalId,
        string Phone,
        string Email,
        Guid MunicipalityId,
        string Address,
        string LanguageCode,
        bool AcceptsTerms,
        bool AcceptsPrivacy,
        string? Website,
        Guid IdempotencyKey);
}
