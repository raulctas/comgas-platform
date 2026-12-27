using Comgas.Application.Business.Accounts;
using Comgas.Application.Business.Accounts.Management;
using Comgas.Application.Business.Contracts.Management;
using Comgas.Application.Business.Orders;
using Comgas.Application.Business.Orders.Events;
using Comgas.Application.Business.Orders.Management;
using Comgas.Application.Business.Security;
using Comgas.Domain.Users;
using Comgas.Infrastructure.Accounts;
using Comgas.Infrastructure.Persistence.Repositories;
using Comgas.Infrastructure.Persistence.Seed;
using Comgas.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Comgas.Infrastructure.DependencyInjection;

public static class AccountServiceCollectionExtensions
{
    /// <summary>
    /// Cuentas del panel: Data Protection (claves en DataProtection:KeysPath, compartidas por la API y el worker; sin
    /// ellas el secreto del doble factor y las sesiones no sobreviven a un reinicio), contraseñas, doble factor, enlaces
    /// de las invitaciones y repositorios de usuarios y sesiones.
    /// </summary>
    public static IServiceCollection AddComgasAccounts(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var dataProtection = services.AddDataProtection().SetApplicationName("Comgas");
        var keysPath = configuration["DataProtection:KeysPath"];
        if (!string.IsNullOrWhiteSpace(keysPath))
        {
            dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));
        }

        services.AddSingleton<ISecretProtector, DataProtectionSecretProtector>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ITwoFactorAuthenticator, TotpAuthenticator>();
        services.AddScoped<IAccountLinks, AccountLinks>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserSessionRepository, UserSessionRepository>();
        services.AddOptions<SeedOptions>().Bind(configuration.GetSection(SeedOptions.SectionName));
        services.AddScoped<AdministratorInvitation>();
        services.AddScoped<FirstAdministrator>();
        services.AddScoped<ManagerInvitation>();
        services.AddScoped<ManualEmailConfirmation>();
        services.AddScoped<ManualTwoFactorReset>();
        services.AddScoped<ManualEmailChange>();
        services.AddScoped<SampleOrders>();
        services.AddScoped<ManagedOrderDetailMapper>();
        services.AddScoped<AccountMessages>();
        services.AddSingleton<PickupCodes>();
        services.AddScoped<PickupCodeCheck>();
        services.AddScoped<ManagedOrderAccess>();
        services.AddScoped<ManagedContractAccess>();
        services.AddScoped<CylinderRegistry>();
        services.AddScoped<OrderEmails>();
        return services;
    }
}
