using Comgas.Application.Business.Emails;
using Comgas.Application.Business.Payments;
using Comgas.Application.Business.Payments.Commands;
using Comgas.Application.Business.Payments.Events;
using Comgas.Domain.Payments;
using Comgas.Infrastructure.Payments;
using Comgas.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Comgas.Infrastructure.DependencyInjection;

public static class PaymentServiceCollectionExtensions
{
    /// <summary>
    /// Pasarela de pago (sección PaymentGateway), Data Protection para el QR y el token de los enlaces (claves en
    /// DataProtection:KeysPath, compartidas por la API y el worker), enlaces de la web y el QR de los correos.
    /// </summary>
    public static IServiceCollection AddComgasPayments(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var dataProtection = services.AddDataProtection().SetApplicationName("Comgas");
        var keysPath = configuration["DataProtection:KeysPath"];
        if (!string.IsNullOrWhiteSpace(keysPath))
        {
            dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));
        }

        services.AddOptions<PaymentGatewayOptions>().Bind(configuration.GetSection(PaymentGatewayOptions.SectionName));
        services.AddOptions<PaymentOptions>().Bind(configuration.GetSection(PaymentOptions.SectionName));
        services.AddSingleton<FakePaymentGateway>();
        services.AddSingleton<IPaymentGateway>(provider => provider.GetRequiredService<FakePaymentGateway>());
        services.AddSingleton<ISecretProtector, DataProtectionSecretProtector>();
        services.AddScoped<IOrderLinks, OrderLinks>();
        services.AddSingleton<Application.Business.Accounts.IPasswordHasher, Accounts.Pbkdf2PasswordHasher>();
        services.AddSingleton<Application.Business.Accounts.ITwoFactorAuthenticator, Accounts.TotpAuthenticator>();
        services.AddScoped<Application.Business.Accounts.IAccountLinks, Accounts.AccountLinks>();
        services.AddScoped<Domain.Users.IUserRepository, Persistence.Repositories.UserRepository>();
        services.AddScoped<Domain.Users.IUserSessionRepository, Persistence.Repositories.UserSessionRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<PaidOrderEmailData>();
        services.AddScoped<IEmailAttachmentProvider, PickupQrAttachmentProvider>();
        services.AddSingleton<Application.Business.Orders.Queries.IQrCodeRenderer, QrCodeRenderer>();
        return services;
    }
}
