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
//                                        cambia el correo con el que entra un gestor o un administrador
//   comgas.host create-sample-orders [--email <correo>]
//                                        crea pedidos de ejemplo (nunca en producción); con --email, también dos de ese cliente
//   comgas.host delete-sample-orders     borra los pedidos y los contratos de ejemplo
var command = args.Length > 0 ? args[0] : null;
var maintenance = command is "migrate" or "seed" or "create-admin" or "create-manager" or "confirm-email" or "disable-two-factor" or "change-email" or "create-sample-orders" or "delete-sample-orders";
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

if (command is "create-admin" or "create-manager")
{
    var email = Option("--email");
    if (string.IsNullOrWhiteSpace(email))
    {
        Console.Error.WriteLine($"Usage: comgas.host {command} --email <email> [--name <full name>]");
        return 1;
    }

    await using var scope = app.Services.CreateAsyncScope();
    try
    {
        var link = command == "create-admin"
            ? await scope.ServiceProvider.GetRequiredService<FirstAdministrator>().InviteAsync(email, Option("--name") ?? "Administrador", CancellationToken.None)
            : await scope.ServiceProvider.GetRequiredService<ManagerInvitation>().InviteAsync(email, Option("--name") ?? "Gestor", CancellationToken.None);
        Console.WriteLine($"Enlace para crear la contraseña (vale {FirstAdministrator.LinkValidity.TotalHours:0} horas):");
        Console.WriteLine(link);
        return 0;
    }
    catch (InvalidOperationException exception)
    {
        Console.Error.WriteLine(exception.Message);
        return 2;
    }
}

if (command == "disable-two-factor")
{
    var email = Option("--email");
    if (string.IsNullOrWhiteSpace(email))
    {
        Console.Error.WriteLine("Usage: comgas.host disable-two-factor --email <email>");
        return 1;
    }

    await using var scope = app.Services.CreateAsyncScope();
    try
    {
        var disabled = await scope.ServiceProvider.GetRequiredService<ManualTwoFactorReset>().DisableAsync(email, CancellationToken.None);
        Console.WriteLine(disabled ? "Doble factor desactivado." : "La cuenta no tenía el doble factor activado.");
        return 0;
    }
    catch (InvalidOperationException exception)
    {
        Console.Error.WriteLine(exception.Message);
        return 2;
    }
}

if (command == "change-email")
{
    var (email, newEmail) = (Option("--email"), Option("--new-email"));
    if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(newEmail))
    {
        Console.Error.WriteLine("Usage: comgas.host change-email --email <email> --new-email <email>");
        return 1;
    }

    await using var scope = app.Services.CreateAsyncScope();
    try
    {
        var mustConfirm = await scope.ServiceProvider.GetRequiredService<ManualEmailChange>().ChangeAsync(email, newEmail, CancellationToken.None);
        Console.WriteLine("Correo cambiado. La contraseña sigue siendo la misma.");
        if (mustConfirm)
        {
            Console.WriteLine("Es de un cliente: para que pueda comprar, falta confirmar el correo nuevo (confirm-email).");
        }

        return 0;
    }
    catch (InvalidOperationException exception)
    {
        Console.Error.WriteLine(exception.Message);
        return 2;
    }
}

if (command == "confirm-email")
{
    var email = Option("--email");
    if (string.IsNullOrWhiteSpace(email))
    {
        Console.Error.WriteLine("Usage: comgas.host confirm-email --email <email>");
        return 1;
    }

    await using var scope = app.Services.CreateAsyncScope();
    try
    {
        var confirmed = await scope.ServiceProvider.GetRequiredService<ManualEmailConfirmation>().ConfirmAsync(email, CancellationToken.None);
        Console.WriteLine(confirmed ? "Correo confirmado." : "El correo ya estaba confirmado.");
        return 0;
    }
    catch (InvalidOperationException exception)
    {
        Console.Error.WriteLine(exception.Message);
        return 2;
    }
}

if (command is "create-sample-orders" or "delete-sample-orders")
{
    await using var scope = app.Services.CreateAsyncScope();
    var samples = scope.ServiceProvider.GetRequiredService<SampleOrders>();
    try
    {
        Console.WriteLine(command == "create-sample-orders"
            ? $"Pedidos de ejemplo creados: {await samples.CreateAsync(Option("--email"), CancellationToken.None)}."
            : $"Pedidos de ejemplo borrados: {await samples.DeleteAsync(CancellationToken.None)}.");
        return 0;
    }
    catch (InvalidOperationException exception)
    {
        Console.Error.WriteLine(exception.Message);
        return 2;
    }
}

app.UseComgasApi(requestLogging: pipeline => pipeline.UseSerilogRequestLogging());

await app.RunAsync();
return 0;

// El valor que sigue a una opción de las órdenes de mantenimiento (--email ana@…).
string? Option(string name) => args.SkipWhile(argument => argument != name).Skip(1).FirstOrDefault();

/// <summary>Pública para los tests con WebApplicationFactory.</summary>
public partial class Program;
