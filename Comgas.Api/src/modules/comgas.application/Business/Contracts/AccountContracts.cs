using System.ComponentModel.DataAnnotations;
using Comgas.Application.Business.Catalog;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;

namespace Comgas.Application.Business.Contracts;

/// <summary>Contrato de la cuenta del cliente: sus propios datos, sin el carné.</summary>
public sealed record AccountContractDto(
    string ContractNumber,
    CustomerSegment Segment,
    string? BusinessName,
    string HolderFullName,
    string MunicipalityName,
    string ProvinceName,
    ContractStatus Status,
    int HeldCylindersQuantity,
    DateTime CreatedAt);

/// <summary>GET ~/accounts/me/contracts: los contratos de la cuenta del cliente, el más reciente primero.</summary>
public sealed record GetAccountContractsQuery : Query<IReadOnlyList<AccountContractDto>>;

public sealed class GetAccountContractsQueryHandler(
    IContractRepository contracts,
    ICylinderRepository cylinders,
    ICatalogReadRepository catalog,
    IUserContextProvider currentUser) : QueryHandler<GetAccountContractsQuery, IReadOnlyList<AccountContractDto>>
{
    public override async Task<IReadOnlyList<AccountContractDto>> Handle(GetAccountContractsQuery query, CancellationToken cancellationToken)
    {
        var owned = await contracts.GetByOwner(currentUser.GetRequiredUserId(), cancellationToken);
        var result = new List<AccountContractDto>(owned.Count);
        foreach (var contract in owned)
        {
            result.Add(await AccountContracts.ToDto(contract, cylinders, catalog, cancellationToken));
        }

        return result;
    }
}

/// <summary>
/// POST ~/accounts/me/contracts: añade a la cuenta un contrato que ya existe, con su número y el carné del titular. Si
/// el número no existe o el carné no es el del titular, el mismo ContractNotLinkable (sin decir cuál de los dos falla).
/// Si ya es de otra cuenta, ContractAlreadyLinked (409).
/// </summary>
public sealed record LinkAccountContractCommand : Command<AccountContractDto>
{
    [Required, StringLength(20)]
    public required string ContractNumber { get; init; }

    [Required, RegularExpression("^[0-9]{11}$")]
    public required string NationalId { get; init; }
}

public sealed class LinkAccountContractCommandHandler(
    IUnitOfWork unitOfWork,
    IContractRepository contracts,
    ICylinderRepository cylinders,
    ICatalogReadRepository catalog,
    IUserContextProvider currentUser) : CommandHandler<LinkAccountContractCommand, AccountContractDto>(unitOfWork)
{
    public override async Task<AccountContractDto> Handle(LinkAccountContractCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var contract = Comgas.Domain.Contracts.ContractNumber.TryParse(command.ContractNumber, out var number)
            ? await contracts.FindByNumber(number, cancellationToken)
            : null;
        if (contract is null || !contract.IsHeldBy(command.NationalId))
        {
            throw new ComgasException(ComgasErrors.ContractNotLinkable, "The contract number or the holder's national id is not correct.");
        }

        contract.AssignTo(currentUser.GetRequiredUserId());
        await UnitOfWork.CommitAsync(cancellationToken);
        return await AccountContracts.ToDto(contract, cylinders, catalog, cancellationToken);
    }
}

internal static class AccountContracts
{
    public static async Task<AccountContractDto> ToDto(Contract contract, ICylinderRepository cylinders, ICatalogReadRepository catalog, CancellationToken cancellationToken)
    {
        var location = await catalog.FindMunicipalityLocation(contract.MunicipalityId, cancellationToken)
            ?? throw new NotFoundException("Municipality", contract.MunicipalityId);
        var held = await cylinders.CountHeldBy(contract.Id, cancellationToken);
        return new AccountContractDto(
            contract.Number.Value,
            contract.Segment,
            contract.BusinessName,
            contract.HolderFullName,
            location.MunicipalityName,
            location.ProvinceName,
            contract.Status,
            held,
            contract.TermsAcceptedAt);
    }
}
