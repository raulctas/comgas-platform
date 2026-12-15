using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Contracts;
using Comgas.Application.Business.Orders;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Infrastructure.Time;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;
using Comgas.Domain.Emails;
using Comgas.Domain.Locations;
using Comgas.Domain.Orders;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;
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
        services.AddScoped<ReferenceDataSeeder>();
        services.AddOptions<Persistence.Seed.SeedOptions>().Bind(configuration.GetSection(Persistence.Seed.SeedOptions.SectionName));
        services.AddScoped<IContractRepository, ContractRepository>();
        services.AddScoped<IContractNumberSequence, ContractNumberSequence>();
        services.AddScoped<ContractNumberGenerator>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<ICylinderRepository, CylinderRepository>();
        services.AddScoped<Domain.Invoices.IInvoiceRepository, InvoiceRepository>();
        services.AddScoped<Domain.Invoices.IInvoiceIssuerRepository, InvoiceIssuerRepository>();
        services.AddScoped<Domain.Invoices.IInvoiceNumberSequence, InvoiceNumberSequence>();
        services.AddScoped<Application.Business.Invoices.IElectronicInvoiceProvider, Invoices.FakeElectronicInvoiceProvider>();
        services.AddSingleton<Application.Business.Invoices.IInvoiceReportGenerator, Invoices.InvoiceReportGenerator>();
        services.AddScoped<Application.Business.Emails.IEmailAttachmentProvider, Invoices.InvoicePdfAttachmentProvider>();
        services.AddOptions<Application.Business.Invoices.InvoiceOptions>().Bind(configuration.GetSection(Application.Business.Invoices.InvoiceOptions.SectionName));
        services.AddScoped<OrderDetailMapper>();
        services.AddOptions<Application.Business.Orders.Commands.OrderOptions>().Bind(configuration.GetSection(Application.Business.Orders.Commands.OrderOptions.SectionName));
        services.AddOptions<ContractOptions>().Bind(configuration.GetSection(ContractOptions.SectionName));
        services.AddOptions<CommercialNotificationOptions>().Bind(configuration.GetSection(CommercialNotificationOptions.SectionName));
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
