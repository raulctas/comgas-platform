using Comgas.Host.Security;
using Comgas.Application;
using Comgas.BuildingBlocks.Host;
using Comgas.BuildingBlocks.Host.DependencyInjection;
using Comgas.Infrastructure.DependencyInjection;
using Comgas.Infrastructure.Persistence.Seed;
using Serilog;

// comgas.host seed --reference-data: carga los datos de arranque (productos y puntos de entrega) y termina.
var seeding = args.Length > 0 && args[0] == "seed";
var builder = WebApplication.CreateBuilder(seeding ? [] : args);

// Logs según la sección Serilog de appsettings: consola y un fichero por día, con CorrelationId y UserId.
builder.Services.AddSerilog((services, logger) => logger.ReadFrom.Configuration(builder.Configuration).ReadFrom.Services(services));

builder.Services.AddComgasApi(builder.Configuration);
builder.Services.AddComgasMediator(ApplicationAssembly.Reference);
builder.Services.AddComgasPersistence(builder.Configuration);
builder.Services.AddComgasEmails(builder.Configuration);
builder.Services.AddComgasPayments(builder.Configuration);
builder.Services.AddComgasSessions();
if (builder.Environment.IsDevelopment())
{
    // En local: migraciones y datos de desarrollo al arrancar (sección DevelopmentDatabase).
    builder.Services.AddComgasDevelopmentDatabase(builder.Configuration);
}

var app = builder.Build();

if (seeding)
{
    if (!args.Contains("--reference-data"))
    {
        Console.Error.WriteLine("Usage: comgas.host seed --reference-data");
        return 1;
    }

    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<ReferenceDataSeeder>().LoadAsync(includeDevelopmentOnly: false, CancellationToken.None);
    return 0;
}

app.UseComgasApi(requestLogging: pipeline => pipeline.UseSerilogRequestLogging());

await app.RunAsync();
return 0;

/// <summary>Pública para los tests con WebApplicationFactory.</summary>
public partial class Program;
