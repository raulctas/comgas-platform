using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Comgas.Infrastructure.Persistence;

/// <summary>/health: la API está sana si puede conectarse a MySQL.</summary>
public sealed class DatabaseHealthCheck(ComgasDbContext database) : IHealthCheck
{
    public const string Name = "database";

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await database.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("The database is not reachable.");
}
