using Comgas.Application;
using Comgas.BuildingBlocks.Host;
using Comgas.BuildingBlocks.Host.DependencyInjection;
using Comgas.Infrastructure.DependencyInjection;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Logs según la sección Serilog de appsettings: consola y un fichero por día, con CorrelationId y UserId.
builder.Services.AddSerilog((services, logger) => logger.ReadFrom.Configuration(builder.Configuration).ReadFrom.Services(services));

builder.Services.AddComgasApi(builder.Configuration);
builder.Services.AddComgasMediator(ApplicationAssembly.Reference);
builder.Services.AddComgasPersistence(builder.Configuration);
builder.Services.AddComgasEmails(builder.Configuration);
if (builder.Environment.IsDevelopment())
{
    // En local: migraciones y datos de desarrollo al arrancar (sección DevelopmentDatabase).
    builder.Services.AddComgasDevelopmentDatabase(builder.Configuration);
}

var app = builder.Build();

app.UseComgasApi(requestLogging: pipeline => pipeline.UseSerilogRequestLogging());

await app.RunAsync();

/// <summary>Pública para los tests con WebApplicationFactory.</summary>
public partial class Program;
