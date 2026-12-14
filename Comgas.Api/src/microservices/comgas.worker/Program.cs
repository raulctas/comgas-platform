using Comgas.Application;
using Comgas.BuildingBlocks.Host.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddComgasMediator(ApplicationAssembly.Reference);

using var host = builder.Build();

await host.RunAsync();
