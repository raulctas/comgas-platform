using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Infrastructure.Time;
using Comgas.Domain.Emails;
using Comgas.Infrastructure.Persistence;
using Comgas.Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Comgas.Infrastructure.DependencyInjection;

public static class PersistenceServiceCollectionExtensions
{
    /// <summary>
    /// Base de datos (ConnectionStrings:Comgas), unidad de trabajo, comprobación de salud de la base de datos y reloj del
    /// negocio (BusinessTime:TimeZoneId).
    /// Sin cadena de conexión la aplicación no arranca.
    /// </summary>
    public static IServiceCollection AddComgasPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString(ComgasDatabase.ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException($"The connection string 'ConnectionStrings:{ComgasDatabase.ConnectionStringName}' is missing.");
        }

        services.AddDbContext<ComgasDbContext>(options => options.UseComgasMySql(connectionString));
        services.AddScoped<ComgasDbContextBase>(provider => provider.GetRequiredService<ComgasDbContext>());
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IOutboxEmailRepository, OutboxEmailRepository>();
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>(DatabaseHealthCheck.Name);

        services.AddOptions<BusinessTimeOptions>()
            .Bind(configuration.GetSection(BusinessTimeOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        return services;
    }
}
