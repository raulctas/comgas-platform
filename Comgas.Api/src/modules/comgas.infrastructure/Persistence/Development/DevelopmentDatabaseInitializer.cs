using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Comgas.Infrastructure.Persistence.Development;

/// <summary>
/// Al arrancar la API en desarrollo: aplica las migraciones pendientes y carga los datos de desarrollo, antes de atender
/// la primera petición.
/// </summary>
public sealed class DevelopmentDatabaseInitializer(
    IServiceScopeFactory scopes,
    IOptions<DevelopmentDatabaseOptions> options,
    ILogger<DevelopmentDatabaseInitializer> logger) : IHostedService
{
    private static readonly Action<ILogger, Exception?> Migrated = LoggerMessage.Define(
        LogLevel.Information, new EventId(1, nameof(Migrated)), "Development database migrated");

    private static readonly Action<ILogger, string, Exception?> Loaded = LoggerMessage.Define<string>(
        LogLevel.Information, new EventId(2, nameof(Loaded)), "Development data loaded: {Data}");

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!options.Value.MigrateOnStartup)
        {
            return;
        }

        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ComgasDbContext>().Database.MigrateAsync(cancellationToken);
        Migrated(logger, null);

        if (!options.Value.LoadDevelopmentData)
        {
            return;
        }

        foreach (var data in scope.ServiceProvider.GetServices<IDevelopmentData>())
        {
            await data.LoadAsync(cancellationToken);
            Loaded(logger, data.GetType().Name, null);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
