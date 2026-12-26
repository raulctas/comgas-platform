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
//   comgas.host create-admin --email <correo> [--name <nombre>]
//                                        crea el primer administrador y escribe su enlace para crear la contraseña
//   comgas.host create-manager --email <correo> [--name <nombre>]
//                                        crea un gestor y escribe su enlace para crear la contraseña
//   comgas.host confirm-email --email <correo>
//                                        confirma a mano el correo de un cliente (mientras no haya correo)
//   comgas.host disable-two-factor --email <correo>
//                                        quita el doble factor de una cuenta, que vuelve a entrar solo con su contraseña
//   comgas.host change-email --email <correo> --new-email <correo nuevo>
//                                        cambia el correo con el que entra una cuenta (si es de un cliente, hay que confirmarlo después)
//   comgas.host create-sample-orders [--email <correo>]
//                                        crea pedidos de ejemplo (nunca en producción); con --email, también dos de ese cliente
//   comgas.host delete-sample-orders     borra los pedidos y los contratos de ejemplo
//   comgas.host delete-test-orders       borra los pedidos de la cuenta de prueba (PaymentGateway:TestAccountEmail)
var command = args.Length > 0 ? args[0] : null;
var maintenance = command is "migrate" or "seed" or "create-admin" or "create-manager" or "confirm-email" or "disable-two-factor" or "change-email" or "create-sample-orders" or "delete-sample-orders" or "delete-test-orders";
var builder = WebApplication.CreateBuilder(maintenance ? [] : args);

// Logs según la sección Serilog de appsettings: consola y un fichero por día, con CorrelationId y UserId.
builder.Services.AddSerilog((services, logger) => logger.ReadFrom.Configuration(builder.Configuration).ReadFrom.Services(services));

builder.Services.AddComgasApi(builder.Configuration);
builder.Services.AddComgasMediator(ApplicationAssembly.Reference);
builder.Services.AddComgasPersistence(builder.Configuration);
builder.Services.AddComgasEmails(builder.Configuration);
builder.Services.AddComgasAccounts(builder.Configuration);
builder.Services.AddComgasPayments(builder.Configuration);
builder.Services.AddComgasSessions();
if (builder.Environment.IsDevelopment())
{
    // En local: migraciones y datos de desarrollo al arrancar (sección DevelopmentDatabase).
    builder.Services.AddComgasDevelopmentDatabase(builder.Configuration);
}

var app = builder.Build();

switch (command)
{
    case "migrate":
        return await Maintain(services => services.GetRequiredService<ComgasDbContext>().Database.MigrateAsync());

    case "seed":
        return !args.Contains("--reference-data") ? Usage("seed --reference-data") : await Maintain(async services =>
        {
            await services.GetRequiredService<ReferenceDataSeeder>().LoadAsync(includeDevelopmentOnly: false, CancellationToken.None);
            await services.GetRequiredService<AdministratorInvitation>().LoadAsync(CancellationToken.None);
        });

    case "create-admin" or "create-manager":
        return Option("--email") is not { } invited ? Usage($"{command} --email <email> [--name <full name>]") : await Maintain(async services =>
        {
            var link = command == "create-admin"
                ? await services.GetRequiredService<FirstAdministrator>().InviteAsync(invited, Option("--name") ?? "Administrador", CancellationToken.None)
                : await services.GetRequiredService<ManagerInvitation>().InviteAsync(invited, Option("--name") ?? "Gestor", CancellationToken.None);
            Console.WriteLine($"Enlace para crear la contraseña (vale {FirstAdministrator.LinkValidity.TotalHours:0} horas):");
            Console.WriteLine(link);
        });

    case "disable-two-factor":
        return Option("--email") is not { } staff ? Usage("disable-two-factor --email <email>") : await Maintain(async services =>
        {
            var disabled = await services.GetRequiredService<ManualTwoFactorReset>().DisableAsync(staff, CancellationToken.None);
            Console.WriteLine(disabled ? "Doble factor desactivado." : "La cuenta no tenía el doble factor activado.");
        });

    case "change-email":
        return Option("--email") is not { } current || Option("--new-email") is not { } newEmail ? Usage("change-email --email <email> --new-email <email>") : await Maintain(async services =>
        {
            var mustConfirm = await services.GetRequiredService<ManualEmailChange>().ChangeAsync(current, newEmail, CancellationToken.None);
            Console.WriteLine("Correo cambiado. La contraseña sigue siendo la misma.");
            if (mustConfirm)
            {
                Console.WriteLine("Es de un cliente: para que pueda comprar, falta confirmar el correo nuevo (confirm-email).");
            }
        });

    case "confirm-email":
        return Option("--email") is not { } customer ? Usage("confirm-email --email <email>") : await Maintain(async services =>
        {
            var confirmed = await services.GetRequiredService<ManualEmailConfirmation>().ConfirmAsync(customer, CancellationToken.None);
            Console.WriteLine(confirmed ? "Correo confirmado." : "El correo ya estaba confirmado.");
        });

    case "create-sample-orders":
        return await Maintain(async services =>
            Console.WriteLine($"Pedidos de ejemplo creados: {await services.GetRequiredService<SampleOrders>().CreateAsync(Option("--email"), CancellationToken.None)}."));

    case "delete-sample-orders":
        return await Maintain(async services =>
            Console.WriteLine($"Pedidos de ejemplo borrados: {await services.GetRequiredService<SampleOrders>().DeleteAsync(CancellationToken.None)}."));

    case "delete-test-orders":
        return await Maintain(async services =>
            Console.WriteLine($"Pedidos de prueba borrados: {await services.GetRequiredService<SampleOrders>().DeleteTestOrdersAsync(CancellationToken.None)}."));
}

app.UseComgasApi(requestLogging: pipeline => pipeline.UseSerilogRequestLogging());

await app.RunAsync();
return 0;

// El valor que sigue a una opción de las órdenes de mantenimiento (--email ana@…); null si falta o está en blanco.
string? Option(string name) => args.SkipWhile(argument => argument != name).Skip(1).FirstOrDefault() is { } value && !string.IsNullOrWhiteSpace(value) ? value : null;

// Falta una opción: explica cómo se usa y termina con 1.
int Usage(string usage)
{
    Console.Error.WriteLine($"Usage: comgas.host {usage}");
    return 1;
}

// Hace el trabajo de una orden y termina con 0, o con 2 y el motivo si no se puede hacer.
async Task<int> Maintain(Func<IServiceProvider, Task> work)
{
    await using var scope = app.Services.CreateAsyncScope();
    try
    {
        await work(scope.ServiceProvider);
        return 0;
    }
    catch (InvalidOperationException exception) when (command is not ("migrate" or "seed"))
    {
        await Console.Error.WriteLineAsync(exception.Message);
        return 2;
    }
}

/// <summary>Pública para los tests con WebApplicationFactory.</summary>
public partial class Program;
