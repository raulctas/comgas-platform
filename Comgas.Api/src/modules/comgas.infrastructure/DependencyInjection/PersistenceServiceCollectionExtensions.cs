using Comgas.Application.Business.Accounts.Management;
using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Complaints;
using Comgas.Application.Business.Contracts;
using Comgas.Application.Business.Contracts.Management;
using Comgas.Application.Business.Orders;
using Comgas.Application.Business.Orders.Management;
using Comgas.Application.Business.Sales;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Infrastructure.Time;
using Comgas.Domain.Complaints;
using Comgas.Domain.Contacts;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;
using Comgas.Domain.Emails;
using Comgas.Domain.Locations;
using Comgas.Domain.Orders;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;
using Comgas.Domain.Sales;
using Comgas.Infrastructure.Persistence;
using Comgas.Infrastructure.Persistence.Repositories;
using Comgas.Infrastructure.Persistence.Seed;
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
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IMunicipalityRepository, MunicipalityRepository>();
        services.AddScoped<IPickupPointRepository, PickupPointRepository>();
        services.AddScoped<ICatalogReadRepository, CatalogReadRepository>();
        services.AddScoped<IManagedOrderReadRepository, ManagedOrderReadRepository>();
        services.AddScoped<IPeopleReadRepository, PeopleReadRepository>();
        services.AddScoped<IManagedContractReadRepository, ManagedContractReadRepository>();
        services.AddScoped<ICustomerOrderReadRepository, CustomerOrderReadRepository>();
        services.AddScoped<ISalesQuotaRepository, SalesQuotaRepository>();
        services.AddScoped<ISalesReadRepository, SalesReadRepository>();
        services.AddScoped<IComplaintRepository, ComplaintRepository>();
        services.AddScoped<IComplaintReadRepository, ComplaintReadRepository>();
        services.AddScoped<ReferenceDataSeeder>();
        services.AddScoped<IContractRepository, ContractRepository>();
        services.AddScoped<IContactRepository, ContactRepository>();
        services.AddScoped<IContractNumberSequence, ContractNumberSequence>();
        services.AddScoped<ContractNumberGenerator>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<ICylinderRepository, CylinderRepository>();
        services.AddOptions<ContractOptions>().Bind(configuration.GetSection(ContractOptions.SectionName));
        services.AddOptions<AccountOptions>().Bind(configuration.GetSection(AccountOptions.SectionName));
        services.AddOptions<CommercialNotificationOptions>().Bind(configuration.GetSection(CommercialNotificationOptions.SectionName));
        services.AddOptions<ComplaintOptions>().Bind(configuration.GetSection(ComplaintOptions.SectionName));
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
