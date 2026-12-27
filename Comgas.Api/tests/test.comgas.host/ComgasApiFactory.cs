using System.Net.Http.Json;
using System.Text.Json;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Comgas.Host.Tests;

/// <summary>
/// La API real con el MySQL de los tests, el controller de pruebas y límites bajos. El cliente va por HTTPS, porque las
/// cookies de sesión y antiforgery son Secure.
/// </summary>
public sealed class ComgasApiFactory(string? connectionString = null) : WebApplicationFactory<Program>
{
    public const string AllowedOrigin = "https://test.energycomgas.com";

    /// <summary>Accesos por minuto. Alto por defecto, para que no estorbe a las pruebas que entran varias veces.</summary>
    public string SessionsPermitLimit { get; init; } = "200";

    /// <summary>Quejas y sugerencias por hora.</summary>
    public string PublicMessagesPermitLimit { get; init; } = "200";

    public HttpClient CreateHttpsClient() =>
        CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = true });

    /// <summary>Un cliente nuevo con la sesión abierta y el token antiforgery; por defecto, con el correo confirmado.</summary>
    public async Task<HttpClient> CreateCustomerClient(bool confirmed = true)
    {
        var client = CreateHttpsClient();
        await RefreshToken(client);
        var email = $"cliente-{Guid.CreateVersion7():N}@example.com";
        var form = new { Email = email, Password = "una contraseña larga", FullName = "Lucía Rodríguez", CountryId = "ES", LanguageCode = "es", AcceptsTerms = true };
        using (var registered = await client.PostAsJsonAsync(new Uri("accounts", UriKind.Relative), form))
        {
            registered.EnsureSuccessStatusCode();
        }

        if (confirmed)
        {
            await using var scope = Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ManualEmailConfirmation>().ConfirmAsync(email, CancellationToken.None);
        }

        await RefreshToken(client);
        return client;
    }

    /// <summary>Añade a la cuenta del cliente quién recoge.</summary>
    public static async Task<Guid> NewContact(HttpClient client, string fullName = "María Pérez García", string nationalId = "85010112345")
    {
        ArgumentNullException.ThrowIfNull(client);
        using var created = await client.PostAsJsonAsync(new Uri("accounts/me/contacts", UriKind.Relative), new { fullName, nationalId, phone = "+53 5 123 4567" });
        created.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement.GetProperty("contactId").GetGuid();
    }

    /// <summary>El token antiforgery va ligado al usuario de la sesión: se pide otro al cambiar de sesión.</summary>
    public static async Task RefreshToken(HttpClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        using var token = await client.GetAsync(new Uri("antiforgery-token", UriKind.Relative));
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", JsonDocument.Parse(await token.Content.ReadAsStringAsync()).RootElement.GetProperty("token").GetString());
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Comgas", connectionString ?? HostDatabase.Value);
        builder.UseSetting("Cors:AllowedOrigins:0", AllowedOrigin);
        builder.UseSetting("RateLimiting:SessionsPermitLimit", SessionsPermitLimit);
        // Cada prueba de compra da de alta su cliente y su contrato: el límite de formularios no debe estorbar.
        builder.UseSetting("RateLimiting:PublicFormsPermitLimit", "200");
        builder.UseSetting("RateLimiting:PublicMessagesPermitLimit", PublicMessagesPermitLimit);
        // La base de datos de los tests ya está migrada (HostAssembly) y no lleva datos de desarrollo.
        builder.UseSetting("DevelopmentDatabase:MigrateOnStartup", "false");
        builder.ConfigureTestServices(services => services.AddControllers().AddApplicationPart(typeof(ProbeController).Assembly));
    }
}
