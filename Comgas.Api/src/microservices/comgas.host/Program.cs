using Comgas.Application;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Host.DependencyInjection;
using Comgas.BuildingBlocks.Host.Users;
using Comgas.Infrastructure.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddComgasMediator(ApplicationAssembly.Reference);
builder.Services.AddComgasPersistence(builder.Configuration);
builder.Services.AddScoped<IUserContextProvider, SystemUserContextProvider>();

var app = builder.Build();

app.MapControllers();

await app.RunAsync();

/// <summary>Pública para los tests con WebApplicationFactory.</summary>
public partial class Program;
