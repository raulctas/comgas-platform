using Comgas.Application;
using Comgas.BuildingBlocks.Host;
using Comgas.BuildingBlocks.Host.DependencyInjection;
using Comgas.Host.Security;
using Comgas.Infrastructure.DependencyInjection;
using Comgas.Infrastructure.Persistence;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Serilog;

// Órdenes de mantenimiento, que hacen su trabajo y terminan (despliegue en el VPS, docs/runbook.md):
//   comgas.host migrate                  aplica las migraciones pendientes de la base de datos
//   comgas.host seed --reference-data    carga los datos de arranque (productos y puntos de entrega)
var command = args.Length > 0 ? args[0] : null;
var maintenance = command is "migrate" or "seed";
var builder = WebApplication.CreateBuilder(maintenance ? [] : args);

// Logs según la sección Serilog de appsettings: consola y un fichero por día, con CorrelationId y UserId.
builder.Services.AddSerilog((services, logger) => logger.ReadFrom.Configuration(builder.Configuration).ReadFrom.Services(services));

builder.Services.AddComgasApi(builder.Configuration);
builder.Services.AddComgasMediator(ApplicationAssembly.Reference);
builder.Services.AddComgasPersistence(builder.Configuration);
builder.Services.AddComgasEmails(builder.Configuration);
builder.Services.AddComgasAccounts(builder.Configuration);
builder.Services.AddComgasSessions();
if (builder.Environment.IsDevelopment())
{
    // En local: migraciones y datos de desarrollo al arrancar (sección DevelopmentDatabase).
    builder.Services.AddComgasDevelopmentDatabase(builder.Configuration);
}

var app = builder.Build();

if (command == "migrate")
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<ComgasDbContext>().Database.MigrateAsync();
    return 0;
}

if (command == "seed")
{
    if (!args.Contains("--reference-data"))
    {
        Console.Error.WriteLine("Usage: comgas.host seed --reference-data");
        return 1;
    }

    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<ReferenceDataSeeder>().LoadAsync(includeDevelopmentOnly: false, CancellationToken.None);
    await scope.ServiceProvider.GetRequiredService<AdministratorInvitation>().LoadAsync(CancellationToken.None);
    return 0;
}

app.UseComgasApi(requestLogging: pipeline => pipeline.UseSerilogRequestLogging());

await app.RunAsync();
return 0;

/// <summary>Pública para los tests con WebApplicationFactory.</summary>
public partial class Program;
