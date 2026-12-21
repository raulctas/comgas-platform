using Comgas.Application.Business.Accounts;
using Comgas.Application.Business.Contracts;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Contracts;
using Comgas.Domain.Users;
using Microsoft.Extensions.Options;

namespace Comgas.Infrastructure.Persistence.Development;

/// <summary>
/// Cliente de ejemplo de desarrollo, con el correo confirmado y dueño de los contratos de ejemplo: con él se prueba la
/// compra en local (también lo usan las pruebas de extremo a extremo de la web). Se carga después de los contratos.
/// </summary>
public sealed class DevelopmentCustomer(
    IUnitOfWork unitOfWork,
    IUserRepository users,
    IContractRepository contracts,
    IPasswordHasher hasher,
    IOptions<ContractOptions> options,
    IDateTimeProvider clock) : IDevelopmentData
{
    public const string Email = "cliente@example.com";

    public const string Password = "Comgas-demo-2027";

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var customer = await users.FindByEmail(Email, cancellationToken);
        if (customer is null)
        {
            customer = User.RegisterCustomer(Email, "Lucía Rodríguez", hasher.Hash(Password), null, "ES", "es", options.Value.TermsVersion, clock.UtcNow);
            customer.MarkEmailConfirmed();
            users.Insert(customer);
        }

        for (var sequence = 101; sequence <= 104; sequence++)
        {
            var contract = await contracts.FindByNumber(ContractNumber.Create(2027, sequence), cancellationToken);
            if (contract is { OwnerUserId: null })
            {
                contract.AssignTo(customer.Id);
            }
        }

        await unitOfWork.CommitAsync(cancellationToken);
    }
}
