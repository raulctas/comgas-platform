using Comgas.Application.Business.Accounts;
using Comgas.Application.Business.Contracts;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Contacts;
using Comgas.Domain.Contracts;
using Comgas.Domain.Users;
using Microsoft.Extensions.Options;

namespace Comgas.Infrastructure.Persistence.Development;

/// <summary>
/// Cliente de ejemplo de desarrollo, con el correo confirmado, el contrato CG-2027-000102 (con un cilindro) y dos contactos: con él se prueba la
/// compra en local (también lo usan las pruebas de extremo a extremo de la web). Se carga después de los contratos.
/// </summary>
public sealed class DevelopmentCustomer(
    IUnitOfWork unitOfWork,
    IUserRepository users,
    IContractRepository contracts,
    IContactRepository contacts,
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

        if (await contracts.FindByNumber(ContractNumber.Create(2027, 102), cancellationToken) is { OwnerUserId: null } contract)
        {
            contract.AssignTo(customer.Id);
            contacts.Insert(new Contact(customer.Id, "María Pérez García", new NationalId("85010112345"), new PhoneNumber("+5350000101")));
            contacts.Insert(new Contact(customer.Id, "Yamila Rodríguez López", new NationalId("90020223456"), new PhoneNumber("+5350000102")));
        }

        await unitOfWork.CommitAsync(cancellationToken);
    }
}
