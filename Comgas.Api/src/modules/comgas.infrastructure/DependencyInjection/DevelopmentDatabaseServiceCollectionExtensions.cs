using Comgas.Infrastructure.Persistence.Development;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Comgas.Infrastructure.DependencyInjection;

public static class DevelopmentDatabaseServiceCollectionExtensions
{
    /// <summary>
    /// Migraciones y datos de desarrollo al arrancar (sección DevelopmentDatabase). Solo lo registra la API en el
    /// entorno Development.
    /// </summary>
    public static IServiceCollection AddComgasDevelopmentDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<DevelopmentDatabaseOptions>().Bind(configuration.GetSection(DevelopmentDatabaseOptions.SectionName));
        services.AddHostedService<DevelopmentDatabaseInitializer>();
        services.AddDevelopmentData<ReferenceDataSeeder>();
        services.AddDevelopmentData<DevelopmentSalesQuotas>();
        services.AddDevelopmentData<DevelopmentContracts>();
        services.AddDevelopmentData<DevelopmentCustomer>();
        services.AddDevelopmentData<AdministratorInvitation>();
        return services;
    }

    /// <summary>Unos datos de desarrollo más. Se cargan en el orden en que se registran.</summary>
    public static IServiceCollection AddDevelopmentData<TData>(this IServiceCollection services)
        where TData : class, IDevelopmentData
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.AddScoped<IDevelopmentData, TData>();
    }
}
