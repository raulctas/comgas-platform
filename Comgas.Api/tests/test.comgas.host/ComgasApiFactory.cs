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

    public HttpClient CreateHttpsClient() =>
        CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = true });

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Comgas", connectionString ?? HostDatabase.Value);
        builder.UseSetting("Cors:AllowedOrigins:0", AllowedOrigin);
        builder.UseSetting("RateLimiting:SessionsPermitLimit", "2");
        // La base de datos de los tests ya está migrada (HostAssembly) y no lleva datos de desarrollo.
        builder.UseSetting("DevelopmentDatabase:MigrateOnStartup", "false");
        builder.ConfigureTestServices(services => services.AddControllers().AddApplicationPart(typeof(ProbeController).Assembly));
    }
}
