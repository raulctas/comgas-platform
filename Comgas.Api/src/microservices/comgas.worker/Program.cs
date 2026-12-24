using Comgas.Application;
using Comgas.Application.Business.Accounts;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Host.DependencyInjection;
using Comgas.BuildingBlocks.Host.Users;
using Comgas.Infrastructure.DependencyInjection;
using Comgas.Worker.Users;
using Comgas.Worker.Workers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

// La configuración se lee junto al ejecutable y no de la carpeta desde la que se lanza (dotnet run --project, servicio).
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = args, ContentRootPath = AppContext.BaseDirectory });

builder.Services.AddSerilog((services, logger) => logger.ReadFrom.Configuration(builder.Configuration).ReadFrom.Services(services));
builder.Services.AddComgasMediator(ApplicationAssembly.Reference);
builder.Services.AddComgasPersistence(builder.Configuration);
builder.Services.AddComgasEmails(builder.Configuration);
// Los casos de uso de cuentas también se registran aquí; las claves son las de la API (DataProtection:KeysPath).
builder.Services.AddComgasAccounts(builder.Configuration);
builder.Services.AddComgasPayments(builder.Configuration);
builder.Services.AddSingleton<ISessionManager, NoSessionManager>();
builder.Services.AddHostedService<OutboxEmailsWorker>();
builder.Services.AddHostedService<UncollectedOrdersWorker>();
builder.Services.AddHostedService<ExpireUnpaidOrdersWorker>();
builder.Services.AddScoped<IUserContextProvider, SystemUserContextProvider>();

using var host = builder.Build();

await host.RunAsync();
