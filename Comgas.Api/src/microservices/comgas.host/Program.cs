using Comgas.Application;
using Comgas.BuildingBlocks.Host.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddComgasMediator(ApplicationAssembly.Reference);

var app = builder.Build();

app.MapControllers();

await app.RunAsync();

/// <summary>Pública para los tests con WebApplicationFactory.</summary>
public partial class Program;
