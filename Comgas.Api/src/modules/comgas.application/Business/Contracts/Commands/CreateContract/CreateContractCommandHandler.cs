using Comgas.Application.Business.Catalog;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain;
using Comgas.Domain.Contracts;
using Comgas.Domain.Locations;
using Microsoft.Extensions.Options;

namespace Comgas.Application.Business.Contracts.Commands.CreateContract;

/// <summary>
/// Comprueba que el municipio tiene servicio, crea el contrato activo con su número y lo guarda. Los correos al titular y
/// a COMGAS SURL los dejan en cola los handlers de CreatedContractDomainEvent, en la misma transacción. Con la sesión de
/// un cliente iniciada, el contrato queda ligado a su cuenta.
/// </summary>
public sealed class CreateContractCommandHandler(
    IUnitOfWork unitOfWork,
    IContractRepository contracts,
    IMunicipalityRepository municipalities,
    ICatalogReadRepository catalog,
    ContractNumberGenerator numbers,
    IUserContextProvider currentUser,
    IDateTimeProvider clock,
    IOptions<ContractOptions> options) : CommandHandler<CreateContractCommand, ContractCreatedDto>(unitOfWork)
{
    public override async Task<ContractCreatedDto> Handle(CreateContractCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (!string.IsNullOrEmpty(command.Website))
        {
            // Un robot: parece que ha ido bien, pero no se guarda nada.
            return new ContractCreatedDto(ContractNumber.Create(clock.Today.Year, 999_999).Value, Contract.MaskName(command.HolderFullName), string.Empty, clock.UtcNow);
        }

        var existing = await contracts.FindByIdempotencyKey(command.IdempotencyKey, cancellationToken);
        if (existing is not null)
        {
            return await Created(existing, cancellationToken);
        }

        var municipality = await municipalities.GetById(command.MunicipalityId, cancellationToken);
        if (!municipality.IsActive)
        {
            throw new ComgasException(ComgasErrors.MunicipalityNotActive, "There is no service in the municipality yet.");
        }

        var details = new ContractDetails(
            command.Segment,
            command.BusinessType,
            command.BusinessName,
            command.TaxId,
            command.HolderFullName,
            NationalIdFrom(command.NationalId),
            PhoneFrom(command.Phone),
            command.Email,
            municipality.Id,
            command.Address,
            command.LanguageCode);
        var number = await numbers.Next(clock.Today.Year, cancellationToken);
        var contract = Contract.Create(number, details, command.AcceptsTerms && command.AcceptsPrivacy, options.Value.TermsVersion, clock.UtcNow, command.IdempotencyKey);
        if (currentUser.Role == UserRole.Customer)
        {
            // Con la sesión de cliente iniciada, el contrato queda en su cuenta.
            contract.AssignTo(currentUser.GetRequiredUserId());
        }

        contracts.Insert(contract);
        await UnitOfWork.CommitAsync(cancellationToken);
        return await Created(contract, cancellationToken);
    }

    private static NationalId NationalIdFrom(string value)
    {
        try
        {
            return new NationalId(value);
        }
        catch (ArgumentException)
        {
            throw new ComgasException(ComgasErrors.InvalidNationalId, "A national id has exactly 11 digits.");
        }
    }

    private static PhoneNumber PhoneFrom(string value)
    {
        try
        {
            return new PhoneNumber(value);
        }
        catch (ArgumentException)
        {
            throw new ComgasException(ComgasErrors.InvalidPhoneNumber, "The phone number needs the country code (+53...).");
        }
    }

    private async Task<ContractCreatedDto> Created(Contract contract, CancellationToken cancellationToken)
    {
        var location = await catalog.FindMunicipalityLocation(contract.MunicipalityId, cancellationToken);
        return new ContractCreatedDto(contract.Number.Value, contract.HolderMaskedName, location?.MunicipalityName ?? string.Empty, contract.CreatedAt);
    }
}
