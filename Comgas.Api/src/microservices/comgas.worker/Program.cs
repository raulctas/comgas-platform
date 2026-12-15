using Comgas.Application;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Host.DependencyInjection;
using Comgas.BuildingBlocks.Host.Users;
using Comgas.Infrastructure.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSerilog((services, logger) => logger.ReadFrom.Configuration(builder.Configuration).ReadFrom.Services(services));
builder.Services.AddComgasMediator(ApplicationAssembly.Reference);
builder.Services.AddComgasPersistence(builder.Configuration);
builder.Services.AddScoped<IUserContextProvider, SystemUserContextProvider>();

using var host = builder.Build();

await host.RunAsync();
