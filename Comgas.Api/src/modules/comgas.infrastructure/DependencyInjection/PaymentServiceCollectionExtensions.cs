using Comgas.Application.Business.Emails;
using Comgas.Application.Business.Orders;
using Comgas.Application.Business.Payments;
using Comgas.Domain.Payments;
using Comgas.Infrastructure.Orders;
using Comgas.Infrastructure.Payments;
using Comgas.Infrastructure.Persistence;
using Comgas.Infrastructure.Persistence.Repositories;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;

namespace Comgas.Infrastructure.DependencyInjection;

public static class PaymentServiceCollectionExtensions
{
    /// <summary>
    /// Pagos y pasarela (sección PaymentGateway). Con la base de datos de producción, la pasarela simulada no se activa
    /// aunque esté configurada: cualquiera podría llevarse un pedido sin pagarlo. Solo la puede usar la cuenta de prueba
    /// (TestAccountEmail), si se indica.
    /// </summary>
    public static IServiceCollection AddComgasPayments(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var database = new MySqlConnectionStringBuilder(configuration.GetConnectionString(ComgasDatabase.ConnectionStringName)!).Database;
        services.AddOptions<PaymentGatewayOptions>()
            .Bind(configuration.GetSection(PaymentGatewayOptions.SectionName))
            .PostConfigure(options =>
            {
                if (string.Equals(database, SampleOrders.ProductionDatabase, StringComparison.OrdinalIgnoreCase) && options.Provider == PaymentProvider.Fake)
                {
                    options.Provider = null;
                }
            });
        services.AddSingleton<FakePaymentGateway>();
        services.AddSingleton<IPaymentGateway>(provider => provider.GetRequiredService<FakePaymentGateway>());
        services.AddScoped<FakePayments>();
        services.AddScoped<PaymentAvailability>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<OrderAccess>();
        services.AddScoped<OrderDetailMapper>();
        services.AddSingleton<IQrCodeRenderer, QrCodeRenderer>();
        services.AddScoped<IEmailAttachmentProvider, PickupCodeAttachmentProvider>();
        return services;
    }
}
