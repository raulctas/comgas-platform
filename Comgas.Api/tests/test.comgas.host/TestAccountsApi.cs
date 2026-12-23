using System.Buffers.Binary;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Comgas.Domain.Contracts;
using Comgas.Domain.Emails;
using Comgas.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Host.Tests;

/// <summary>HU-13 (acceso al panel): invitación, contraseña, doble factor, bloqueo, restablecimiento y baja de gestores.</summary>
[TestClass]
public sealed partial class TestAccountsApi
{
    private const string Password = "una contraseña larga";
    private static readonly ComgasApiFactory Root = new();

    // Estos tests hacen muchos más inicios de sesión de los que permite el límite por minuto.
    private static readonly WebApplicationFactory<Program> Factory =
        Root.WithWebHostBuilder(builder => builder
            .UseSetting("RateLimiting:PublicFormsPermitLimit", "1000")
            .UseSetting("Accounts:AdministratorsRequireTwoFactor", "true"));

    [ClassCleanup]
    public static void DisposeFactory()
    {
        Factory.Dispose();
        Root.Dispose();
    }

    [TestMethod]
    public async Task AnInvitedManagerSetsAPasswordMayActivateTwoFactorAndIsDeactivated()
    {
        using var admin = await SignedIn("Administrator");
        var email = $"gestor-{Guid.CreateVersion7():N}@comgas.example";
        var invited = await Json(await admin.PostAsJsonAsync(Relative("management/staff-members"), new { email, fullName = "Gestor Uno", role = "Manager", languageCode = "es" }), HttpStatusCode.Created);
        var userId = invited.GetProperty("userId").GetGuid();
        Assert.AreEqual("Duplicated", await Code(await admin.PostAsJsonAsync(Relative("management/staff-members"), new { email, fullName = "Otra vez", role = "Administrator" }), HttpStatusCode.Conflict));

        using var manager = await WithToken();
        Assert.AreEqual("InvalidCredentials", await Code(await Login(manager, email, Password), HttpStatusCode.BadRequest), "Sin contraseña todavía.");
        var token = await LinkToken(email, EmailTemplateCode.StaffInvite);
        Assert.AreEqual("InvalidToken", await Code(await Reset(manager, email, "otro-token"), HttpStatusCode.BadRequest));
        Assert.AreEqual("InvalidToken", await Code(await Reset(manager, $"nadie-{Guid.CreateVersion7():N}@comgas.example", token), HttpStatusCode.BadRequest));
        Assert.AreEqual(HttpStatusCode.NoContent, (await Reset(manager, email, token)).StatusCode);

        // Un gestor no está obligado a usar el doble factor: entra con la contraseña y tiene su sesión completa.
        var signedIn = await Json(await Login(manager, email, Password), HttpStatusCode.OK);
        Assert.IsFalse(signedIn.GetProperty("twoFactorSetupRequired").GetBoolean());
        Assert.AreEqual("Manager", signedIn.GetProperty("role").GetString());
        Assert.AreEqual(HttpStatusCode.NoContent, (await manager.GetAsync(Relative("probe/management"))).StatusCode);
        Assert.IsFalse((await Json(await manager.GetAsync(Relative("accounts/me")), HttpStatusCode.OK)).GetProperty("twoFactorSetupRequired").GetBoolean());
        await RefreshToken(manager);
        Assert.AreEqual("TwoFactorSetupRequired", await Code(await manager.PostAsJsonAsync(Relative("accounts/me/two-factor"), new { code = "123456" }), HttpStatusCode.Conflict));

        // Si quiere, puede activarlo; entonces se le pide el código igual que a un administrador.

        var setup = (await Json(await manager.PostAsJsonAsync(Relative("accounts/me/two-factor"), new { }), HttpStatusCode.OK)).GetProperty("setup");
        var secret = setup.GetProperty("secret").GetString()!;
        var step = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;
        StringAssert.StartsWith(setup.GetProperty("provisioningUri").GetString(), "otpauth://totp/");
        Assert.AreEqual("InvalidTwoFactorCode", await Code(await manager.PostAsJsonAsync(Relative("accounts/me/two-factor"), new { code = TotpCode(secret, step - 10) }), HttpStatusCode.BadRequest));
        var enabled = (await Json(await manager.PostAsJsonAsync(Relative("accounts/me/two-factor"), new { code = TotpCode(secret, step) }), HttpStatusCode.OK)).GetProperty("user");
        Assert.IsTrue(enabled.GetProperty("isTwoFactorEnabled").GetBoolean());
        Assert.IsFalse(enabled.GetProperty("twoFactorSetupRequired").GetBoolean());
        Assert.AreEqual(HttpStatusCode.NoContent, (await manager.GetAsync(Relative("probe/management"))).StatusCode);

        await RefreshToken(manager);
        Assert.AreEqual("TwoFactorAlreadyEnabled", await Code(await manager.PostAsJsonAsync(Relative("accounts/me/two-factor"), new { }), HttpStatusCode.Conflict));
        Assert.AreEqual("TwoFactorSetupRequired", await Code(await manager.PostAsJsonAsync(Relative("accounts/me/two-factor"), new { code = TotpCode(secret, step + 1) }), HttpStatusCode.Conflict));
        Assert.AreEqual("InvalidCredentials", await Code(await manager.PutAsJsonAsync(Relative("accounts/me/password"), new { currentPassword = "no es esta", newPassword = "otra contraseña larga" }), HttpStatusCode.BadRequest));
        Assert.AreEqual(HttpStatusCode.NoContent, (await manager.PutAsJsonAsync(Relative("accounts/me/password"), new { currentPassword = Password, newPassword = "otra contraseña larga" })).StatusCode);
        Assert.AreEqual(HttpStatusCode.NoContent, (await manager.DeleteAsync(Relative("sessions/current"))).StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await manager.GetAsync(Relative("accounts/me"))).StatusCode);

        // Con doble factor: hace falta un código, y cada código vale una sola vez.
        await RefreshToken(manager);
        Assert.AreEqual("TwoFactorCodeRequired", await Code(await Login(manager, email, "otra contraseña larga"), HttpStatusCode.BadRequest));
        Assert.AreEqual("InvalidTwoFactorCode", await Code(await Login(manager, email, "otra contraseña larga", TotpCode(secret, step)), HttpStatusCode.BadRequest));
        var full = await Json(await Login(manager, email, "otra contraseña larga", TotpCode(secret, step + 1)), HttpStatusCode.OK);
        Assert.IsFalse(full.GetProperty("twoFactorSetupRequired").GetBoolean());
        var me = await Json(await manager.GetAsync(Relative("accounts/me")), HttpStatusCode.OK);
        Assert.AreEqual(userId, me.GetProperty("userId").GetGuid());
        Assert.IsTrue(me.GetProperty("isTwoFactorEnabled").GetBoolean());
        Assert.IsFalse(me.GetProperty("twoFactorSetupRequired").GetBoolean());

        // La baja cierra sus sesiones; un administrador no se da de baja a sí mismo.
        var adminId = (await Json(await admin.GetAsync(Relative("probe/me")), HttpStatusCode.OK)).GetProperty("userId").GetGuid();
        Assert.AreEqual(HttpStatusCode.NoContent, (await admin.DeleteAsync(Relative($"management/staff-members/{userId}"))).StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await manager.GetAsync(Relative("accounts/me"))).StatusCode);
        Assert.AreEqual("CannotDeactivateYourself", await Code(await admin.DeleteAsync(Relative($"management/staff-members/{adminId}")), HttpStatusCode.Conflict));
        Assert.AreEqual(HttpStatusCode.NotFound, (await admin.DeleteAsync(Relative($"management/staff-members/{Guid.CreateVersion7()}"))).StatusCode);

        using var anonymous = await WithToken();
        Assert.AreEqual("InvalidCredentials", await Code(await Login(anonymous, email, "otra contraseña larga", TotpCode(secret, step + 1)), HttpStatusCode.BadRequest));
        Assert.AreEqual("InvalidToken", await Code(await Reset(anonymous, email, token), HttpStatusCode.BadRequest));
        Assert.AreEqual(HttpStatusCode.NoContent, (await anonymous.PostAsJsonAsync(Relative("password-resets"), new { email })).StatusCode);
        Assert.AreEqual(0, await EmailCount(email, EmailTemplateCode.AccountReset), "Una cuenta dada de baja no recibe enlaces.");
    }

    [TestMethod]
    public async Task FiveWrongPasswordsLockTheAccountUntilThePasswordIsReset()
    {
        using var admin = await SignedIn("Administrator");
        var email = $"admin-{Guid.CreateVersion7():N}@comgas.example";
        await Json(await admin.PostAsJsonAsync(Relative("management/staff-members"), new { email, fullName = "Admin Dos", role = "Administrator", languageCode = "en" }), HttpStatusCode.Created);
        using var client = await WithToken();
        Assert.AreEqual(HttpStatusCode.NoContent, (await Reset(client, email, await LinkToken(email, EmailTemplateCode.StaffInvite))).StatusCode);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            Assert.AreEqual("InvalidCredentials", await Code(await Login(client, email, "contraseña equivocada"), HttpStatusCode.BadRequest));
        }

        Assert.AreEqual("AccountLocked", await Code(await Login(client, email, Password), HttpStatusCode.BadRequest));
        Assert.AreEqual("InvalidCredentials", await Code(await Login(client, $"nadie-{Guid.CreateVersion7():N}@comgas.example", Password), HttpStatusCode.BadRequest));

        Assert.AreEqual(HttpStatusCode.NoContent, (await client.PostAsJsonAsync(Relative("password-resets"), new { email = email.ToUpperInvariant() })).StatusCode);
        Assert.AreEqual(HttpStatusCode.NoContent, (await client.PostAsJsonAsync(Relative("password-resets"), new { email = $"nadie-{Guid.CreateVersion7():N}@comgas.example" })).StatusCode);
        Assert.AreEqual(HttpStatusCode.NoContent, (await Reset(client, email, await LinkToken(email, EmailTemplateCode.AccountReset), "contraseña nueva y larga")).StatusCode);

        var signedIn = await Json(await Login(client, email, "contraseña nueva y larga"), HttpStatusCode.OK);
        Assert.AreEqual("Administrator", signedIn.GetProperty("role").GetString());
        Assert.AreEqual("en", signedIn.GetProperty("languageCode").GetString());

        // Un administrador sí está obligado: sin doble factor, su sesión solo sirve para activarlo.
        Assert.IsTrue(signedIn.GetProperty("twoFactorSetupRequired").GetBoolean());
        Assert.AreEqual("TwoFactorSetupRequired", await Code(await client.GetAsync(Relative("probe/management")), HttpStatusCode.Forbidden));
        Assert.IsTrue((await Json(await client.GetAsync(Relative("accounts/me")), HttpStatusCode.OK)).GetProperty("twoFactorSetupRequired").GetBoolean());
    }

    [TestMethod]
    public async Task ByDefaultAnAdministratorEntersWithoutTwoFactor()
    {
        using var admin = await SignedIn("Administrator");
        var email = $"admin-{Guid.CreateVersion7():N}@comgas.example";
        await Json(await admin.PostAsJsonAsync(Relative("management/staff-members"), new { email, fullName = "Admin Tres", role = "Administrator", languageCode = "es" }), HttpStatusCode.Created);
        // Root, sin el ajuste: así está la API en el VPS mientras se prueba la web.
        using var client = Root.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = true });
        await RefreshToken(client);
        Assert.AreEqual(HttpStatusCode.NoContent, (await Reset(client, email, await LinkToken(email, EmailTemplateCode.StaffInvite))).StatusCode);

        var signedIn = await Json(await Login(client, email, Password), HttpStatusCode.OK);

        Assert.IsFalse(signedIn.GetProperty("twoFactorSetupRequired").GetBoolean());
        Assert.AreEqual(HttpStatusCode.NoContent, (await client.GetAsync(Relative("probe/management"))).StatusCode);
    }

    [TestMethod]
    public async Task AccountEndpointsNeedTheRightSessionAndTheRightPassword()
    {
        using var anonymous = await WithToken();
        using var manager = await SignedIn("Manager");

        Assert.AreEqual(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Relative("accounts/me"))).StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await anonymous.PostAsJsonAsync(Relative("management/staff-members"), new { email = "x@comgas.example", fullName = "X", role = "Manager" })).StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, (await manager.PostAsJsonAsync(Relative("management/staff-members"), new { email = "x@comgas.example", fullName = "X", role = "Manager" })).StatusCode);
        using var admin = await SignedIn("Administrator");
        var english = $"manager-{Guid.CreateVersion7():N}@comgas.example";
        await Json(await admin.PostAsJsonAsync(Relative("management/staff-members"), new { email = english, fullName = "English Manager", role = "Manager", languageCode = "en" }), HttpStatusCode.Created);
        Assert.AreEqual(1, await EmailCount(english, EmailTemplateCode.StaffInvite));
        Assert.AreEqual("InvalidCredentials", await Code(await manager.PutAsJsonAsync(Relative("accounts/me/password"), new { currentPassword = "cualquiera", newPassword = "otra contraseña larga" }), HttpStatusCode.BadRequest), "Una cuenta sin contraseña no la cambia así.");
        Assert.AreEqual("Validation", await Code(await anonymous.PostAsJsonAsync(Relative("sessions"), new { email = "x@comgas.example", password = "p", twoFactorCode = "12" }), HttpStatusCode.BadRequest));
    }

    [TestMethod]
    public async Task ACustomerSignsUpStaysSignedInAndConfirmsTheEmailWithTheLink()
    {
        var email = $"Cliente-{Guid.CreateVersion7():N}@Correo.Example";
        var normalized = email.ToLowerInvariant();
        using var client = await WithToken();
        object Body(string address, string password = Password, bool acceptsTerms = true) =>
            new { email = address, password, fullName = "Luis Pérez", phone = "+34 600 000 000", countryId = "es", languageCode = "es", acceptsTerms };

        Assert.AreEqual(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Relative("accounts"), Body(email, acceptsTerms: false))).StatusCode);
        Assert.AreEqual(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Relative("accounts"), Body(email, password: "corta"))).StatusCode);
        Assert.AreEqual(0, await EmailCount(normalized, EmailTemplateCode.AccountVerify));

        using var created = await client.PostAsJsonAsync(Relative("accounts"), Body(email));
        Assert.AreEqual("/accounts/me", created.Headers.Location?.OriginalString);
        var account = await Json(created, HttpStatusCode.Created);
        var userId = account.GetProperty("userId").GetGuid();
        Assert.AreEqual(normalized, account.GetProperty("email").GetString());
        Assert.IsFalse(account.GetProperty("isEmailConfirmed").GetBoolean());

        // Queda con la sesión iniciada, como cliente y sin doble factor.
        await RefreshToken(client);
        var me = await Json(await client.GetAsync(Relative("accounts/me")), HttpStatusCode.OK);
        Assert.AreEqual("Customer", me.GetProperty("role").GetString());
        Assert.IsFalse(me.GetProperty("isEmailConfirmed").GetBoolean());
        Assert.IsFalse(me.GetProperty("twoFactorSetupRequired").GetBoolean());
        Assert.AreEqual(1, await EmailCount(normalized, EmailTemplateCode.AccountVerify));
        await using (var database = Database())
        {
            var user = await database.Set<Comgas.Domain.Users.User>().SingleAsync(candidate => candidate.Id == userId);
            Assert.AreEqual("ES", user.CountryId);
            Assert.AreEqual("+34 600 000 000", user.Phone);
            Assert.AreEqual("2026-12", user.TermsVersion);
            Assert.IsNotNull(user.LastLoginAt);
        }

        Assert.AreEqual("Duplicated", await Code(await client.PostAsJsonAsync(Relative("accounts"), Body(normalized)), HttpStatusCode.Conflict));

        // Reenviar: llega un enlace nuevo y el anterior deja de valer.
        var first = await LinkToken(normalized, EmailTemplateCode.AccountVerify);
        Assert.AreEqual(HttpStatusCode.NoContent, (await client.PostAsync(Relative("accounts/email-confirmations/resend"), null)).StatusCode);
        Assert.AreEqual(2, await EmailCount(normalized, EmailTemplateCode.AccountVerify));
        var token = await LinkToken(normalized, EmailTemplateCode.AccountVerify);

        using var anonymous = await WithToken();
        Assert.AreEqual("InvalidToken", await Code(await Confirm(anonymous, userId, first), HttpStatusCode.BadRequest));
        Assert.AreEqual("InvalidToken", await Code(await Confirm(anonymous, Guid.CreateVersion7(), token), HttpStatusCode.BadRequest));
        Assert.AreEqual(HttpStatusCode.NoContent, (await Confirm(anonymous, userId, token)).StatusCode);
        Assert.AreEqual("InvalidToken", await Code(await Confirm(anonymous, userId, token), HttpStatusCode.BadRequest));

        Assert.IsTrue((await Json(await client.GetAsync(Relative("accounts/me")), HttpStatusCode.OK)).GetProperty("isEmailConfirmed").GetBoolean());
        Assert.AreEqual("EmailAlreadyConfirmed", await Code(await client.PostAsync(Relative("accounts/email-confirmations/resend"), null), HttpStatusCode.BadRequest));

        // Entra después con su contraseña, sin código.
        using var again = await WithToken();
        Assert.AreEqual("Customer", (await Json(await Login(again, normalized, Password), HttpStatusCode.OK)).GetProperty("role").GetString());
    }

    [TestMethod]
    public async Task OnlyACustomerSessionCanAskForANewConfirmationLink()
    {
        using var anonymous = await WithToken();
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await anonymous.PostAsync(Relative("accounts/email-confirmations/resend"), null)).StatusCode);
        using var manager = await SignedIn("Manager");
        Assert.AreEqual(HttpStatusCode.Forbidden, (await manager.PostAsync(Relative("accounts/email-confirmations/resend"), null)).StatusCode);
    }

    [TestMethod]
    public async Task OnlyACustomerCorrectsTheirProfile()
    {
        using var customers = new ComgasApiFactory();
        using var customer = await customers.CreateCustomerClient();
        var profile = new { fullName = "Lucía R. Soto", phone = "+53 5 123 4567", countryId = "CU", languageCode = "en" };

        await Json(await customer.PutAsJsonAsync(Relative("accounts/me/profile"), profile), HttpStatusCode.OK);
        var saved = await Json(await customer.GetAsync(Relative("accounts/me")), HttpStatusCode.OK);
        Assert.AreEqual("Lucía R. Soto", saved.GetProperty("fullName").GetString());
        Assert.AreEqual("+53 5 123 4567", saved.GetProperty("phone").GetString());
        Assert.AreEqual("CU", saved.GetProperty("countryId").GetString());
        Assert.AreEqual("en", saved.GetProperty("languageCode").GetString());
        Assert.AreEqual(HttpStatusCode.BadRequest, (await customer.PutAsJsonAsync(Relative("accounts/me/profile"), profile with { countryId = "Cuba" })).StatusCode);

        using var manager = await SignedIn("Manager");
        Assert.AreEqual(HttpStatusCode.Forbidden, (await manager.PutAsJsonAsync(Relative("accounts/me/profile"), profile)).StatusCode);
    }

    [TestMethod]
    public async Task ACustomersContractsAreTheOnesTheyContractedAndTheOnesTheyAddWithTheHoldersId()
    {
        using var client = await WithToken();
        var email = $"titular-{Guid.CreateVersion7():N}@correo.example";
        using (var created = await client.PostAsJsonAsync(Relative("accounts"), new { email, password = Password, fullName = "Luis Pérez", countryId = "ES", languageCode = "es", acceptsTerms = true }))
        {
            Assert.AreEqual(HttpStatusCode.Created, created.StatusCode);
        }

        await RefreshToken(client);
        Assert.AreEqual(0, (await Json(await client.GetAsync(Relative("accounts/me/contracts")), HttpStatusCode.OK)).GetArrayLength());

        // Contratado con la sesión iniciada: queda en su cuenta.
        var own = await NewContract(client, "85010112345");
        // Un contrato sin cuenta, de cuando se contrataba sin ella: lo añade con el número y el carné.
        using var anonymous = await WithToken();
        using var customers = new ComgasApiFactory();
        using var previous = await customers.CreateCustomerClient();
        var other = await NewContract(previous, "90020254321");
        await WithoutOwner(other);

        Assert.AreEqual("ContractNotLinkable", await Code(await Link(client, other, "90020254320"), HttpStatusCode.BadRequest));
        Assert.AreEqual("ContractNotLinkable", await Code(await Link(client, "CG-2027-999999-0", "90020254321"), HttpStatusCode.BadRequest));
        Assert.AreEqual(HttpStatusCode.BadRequest, (await Link(client, other, "123")).StatusCode);
        var linked = await Json(await Link(client, other, "90020254321"), HttpStatusCode.OK);
        Assert.AreEqual(other, linked.GetProperty("contractNumber").GetString());
        Assert.AreEqual(HttpStatusCode.OK, (await Link(client, other, "90020254321")).StatusCode, "Añadirlo otra vez no cambia nada.");

        var contracts = await Json(await client.GetAsync(Relative("accounts/me/contracts")), HttpStatusCode.OK);
        CollectionAssert.AreEquivalent(new[] { own, other }, contracts.EnumerateArray().Select(contract => contract.GetProperty("contractNumber").GetString()).ToArray());
        var first = contracts.EnumerateArray().Single(contract => contract.GetProperty("contractNumber").GetString() == own);
        Assert.AreEqual("María Pérez García", first.GetProperty("holderFullName").GetString());
        Assert.AreEqual("Cruces", first.GetProperty("municipalityName").GetString());
        Assert.AreEqual("Cienfuegos", first.GetProperty("provinceName").GetString());
        Assert.AreEqual("Active", first.GetProperty("status").GetString());
        Assert.AreEqual(0, first.GetProperty("heldCylindersQuantity").GetInt32());
        Assert.IsFalse(contracts.GetRawText().Contains("85010112345", StringComparison.Ordinal), "Sin el carné.");

        // Otra cuenta no puede quedarse con un contrato que ya tiene dueño.
        using var stranger = await WithToken();
        using (var created = await stranger.PostAsJsonAsync(Relative("accounts"), new { email = $"otro-{Guid.CreateVersion7():N}@correo.example", password = Password, fullName = "Otro", countryId = "US", languageCode = "en", acceptsTerms = true }))
        {
            Assert.AreEqual(HttpStatusCode.Created, created.StatusCode);
        }

        await RefreshToken(stranger);
        Assert.AreEqual("ContractAlreadyLinked", await Code(await Link(stranger, own, "85010112345"), HttpStatusCode.Conflict));

        using var manager = await SignedIn("Manager");
        Assert.AreEqual(HttpStatusCode.Forbidden, (await manager.GetAsync(Relative("accounts/me/contracts"))).StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Relative("accounts/me/contracts"))).StatusCode);
    }

    private static async Task<string> NewContract(HttpClient client, string nationalId)
    {
        var form = new
        {
            segment = "Family",
            holderFullName = "María Pérez García",
            nationalId,
            phone = "+53 5 123 4567",
            email = "maria@example.com",
            municipalityId = Comgas.Infrastructure.Persistence.Seed.CubaDivision.MunicipalityId(6, 4),
            address = "Calle 1 # 23",
            languageCode = "es",
            acceptsTerms = true,
            acceptsPrivacy = true,
            idempotencyKey = Guid.CreateVersion7(),
        };
        return (await Json(await client.PostAsJsonAsync(Relative("contracts"), form), HttpStatusCode.Created)).GetProperty("contractNumber").GetString()!;
    }

    private static Task<HttpResponseMessage> Link(HttpClient client, string contractNumber, string nationalId) =>
        client.PostAsJsonAsync(Relative("accounts/me/contracts"), new { contractNumber, nationalId });

    private static Task<HttpResponseMessage> Confirm(HttpClient client, Guid userId, string token) =>
        client.PostAsJsonAsync(Relative("accounts/email-confirmations"), new { userId, token });

    private static Uri Relative(string path) => new(path, UriKind.Relative);

    private static Task<HttpResponseMessage> Login(HttpClient client, string email, string password, string? twoFactorCode = null) =>
        client.PostAsJsonAsync(Relative("sessions"), new { email, password, twoFactorCode });

    private static Task<HttpResponseMessage> Reset(HttpClient client, string email, string token, string password = Password) =>
        client.PutAsJsonAsync(Relative("password-resets"), new { email, token, password });

    /// <summary>El token del enlace del último correo de ese tipo (la web lo recibe en ?token=).</summary>
    private static async Task<string> LinkToken(string email, string templateCode)
    {
        await using var database = Database();
        var data = await database.Set<OutboxEmail>()
            .Where(outbox => outbox.RecipientEmail == email && outbox.TemplateCode == templateCode)
            .OrderByDescending(outbox => outbox.CreatedAt)
            .Select(outbox => outbox.TemplateData)
            .FirstAsync();
        var url = JsonDocument.Parse(data).RootElement.EnumerateObject().Single(property => property.Name.EndsWith("Url", StringComparison.Ordinal)).Value.GetString()!;
        return Uri.UnescapeDataString(TokenParameter().Match(url).Groups[1].Value);
    }

    private static async Task<int> EmailCount(string email, string templateCode)
    {
        await using var database = Database();
        return await database.Set<OutboxEmail>().CountAsync(outbox => outbox.RecipientEmail == email && outbox.TemplateCode == templateCode);
    }

    /// <summary>Código TOTP (RFC 6238) de un paso de 30 s, como lo calcula la app de autenticación.</summary>
#pragma warning disable CA5350 // TOTP usa HMAC-SHA1.
    private static string TotpCode(string secret, long step)
    {
        var counter = new byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, step);
        var hash = HMACSHA1.HashData(FromBase32(secret), counter);
        var offset = hash[^1] & 0x0F;
        var value = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        return (value % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }
#pragma warning restore CA5350

    private static byte[] FromBase32(string text)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var bytes = new List<byte>();
        int buffer = 0, bits = 0;
        foreach (var character in text)
        {
            buffer = (buffer << 5) | alphabet.IndexOf(character, StringComparison.Ordinal);
            bits += 5;
            if (bits >= 8)
            {
                bytes.Add((byte)((buffer >> (bits - 8)) & 0xFF));
                bits -= 8;
            }
        }

        return [.. bytes];
    }

    private static async Task<HttpClient> SignedIn(string role)
    {
        var client = Factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = true });
        using var signIn = await client.GetAsync(Relative($"probe/sign-in/{role}"));
        await RefreshToken(client);
        return client;
    }

    private static async Task<HttpClient> WithToken()
    {
        var client = Factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = true });
        await RefreshToken(client);
        return client;
    }

    /// <summary>El token antiforgery va ligado al usuario de la sesión: se pide otro al cambiar de sesión.</summary>
    private static async Task RefreshToken(HttpClient client)
    {
        using var token = await client.GetAsync(Relative("antiforgery-token"));
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", JsonDocument.Parse(await token.Content.ReadAsStringAsync()).RootElement.GetProperty("token").GetString());
    }

    private static async Task<string?> Code(HttpResponseMessage response, HttpStatusCode expected) =>
        (await Json(response, expected)).GetProperty("code").GetString();

    private static async Task<JsonElement> Json(HttpResponseMessage response, HttpStatusCode expected)
    {
        using (response)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.AreEqual(expected, response.StatusCode, body);
            return JsonDocument.Parse(body).RootElement.Clone();
        }
    }

    private static async Task WithoutOwner(string contractNumber)
    {
        await using var database = Database();
        await database.Set<Contract>()
            .Where(contract => contract.Number == ContractNumber.Parse(contractNumber))
            .ExecuteUpdateAsync(update => update.SetProperty(contract => contract.OwnerUserId, (Guid?)null));
    }

    private static ComgasDbContext Database()
    {
        var options = new DbContextOptionsBuilder<ComgasDbContext>();
        options.UseComgasMySql(HostDatabase.Value);
        return new ComgasDbContext(options.Options);
    }

    [GeneratedRegex("[?&]token=([^&]+)")]
    private static partial Regex TokenParameter();
}
