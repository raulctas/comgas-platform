using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Comgas.Host.Tests;

[TestClass]
public sealed class TestHostStartup
{
    /// <summary>
    /// En Development el contenedor valida todos los registros al arrancar: un handler mal registrado falla aquí. También
    /// aplica las migraciones a su propia base de datos, como al arrancar en local.
    /// </summary>
    [TestMethod]
    public async Task HostStartsAndAnswersNotFoundForUnknownRoutes()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Development")
            .UseSetting("ConnectionStrings:Comgas", HostDatabase.For("comgas_host_startup")));
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/unknown", UriKind.Relative));

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }
}
