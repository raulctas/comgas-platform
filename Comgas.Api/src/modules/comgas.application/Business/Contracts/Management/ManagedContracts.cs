using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Comgas.Application.Business.Orders.Management;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain;
using Comgas.Domain.Contracts;
using Comgas.Domain.Locations;

namespace Comgas.Application.Business.Contracts.Management;

/// <summary>GET ~/management/contracts/{contractNumber}: la ficha de un contrato. Se busca en ~/management/customers.</summary>
public sealed record GetManagedContractQuery(string ContractNumber) : Query<ManagedContractDto>;

/// <summary>Una corrección (ChangedFields) o un cambio de estado (StatusTo), con su nota y quién lo hizo.</summary>
public sealed record ContractChangeDto(
    Guid ContractChangeId,
    DateTime ChangedAt,
    string? AuthorName,
    ContractStatus? StatusTo,
    IReadOnlyList<string> ChangedFields,
    string Note);

/// <summary>AccountEmail: la cuenta que lo tiene; null si no está en ninguna. Changes: el más reciente primero.</summary>
public sealed record ManagedContractDto(
    string ContractNumber,
    ContractStatus Status,
    string HolderFullName,
    string? NationalId,
    string? Phone,
    string Email,
    Guid? ProvinceId,
    string? ProvinceName,
    Guid? MunicipalityId,
    string? MunicipalityName,
    string? Address,
    string LanguageCode,
    DateTime CreatedAt,
    string? AccountEmail,
    int HeldCylindersQuantity,
    int OrdersQuantity,
    int OpenOrdersQuantity,
    IReadOnlyList<ContractChangeDto> Changes,
    int RowVersion);

public interface IManagedContractReadRepository : IReadOnlyRepository
{
    /// <summary>Con pickupPointLimit, solo si tiene algún pedido en esos puntos, y solo cuenta esos pedidos.</summary>
    Task<ManagedContractDto?> Find(ContractNumber number, IReadOnlyCollection<Guid>? pickupPointLimit, CancellationToken cancellationToken);
}

/// <summary>
/// PUT ~/management/contracts/{contractNumber}: corrige los datos, con una nota. RowVersion es la de la
/// ficha: si alguien lo cambió después, 409.
/// </summary>
public sealed record UpdateContractCommand : Command<ManagedContractDto>
{
    /// <summary>El de la ruta.</summary>
    [JsonIgnore]
    public string ContractNumber { get; init; } = string.Empty;

    [Required]
    [StringLength(Contract.HolderFullNameMaxLength, MinimumLength = Contract.HolderFullNameMinLength)]
    public string? HolderFullName { get; init; }

    /// <summary>Opcional, como el teléfono y el domicilio: el cliente puede vivir fuera de Cuba.</summary>
    [RegularExpression("^[0-9]{11}$")]
    public string? NationalId { get; init; }

    [StringLength(30)]
    public string? Phone { get; init; }

    [Required]
    [EmailAddress]
    [StringLength(Contract.EmailMaxLength)]
    public string? Email { get; init; }

    public Guid? MunicipalityId { get; init; }

    [StringLength(Contract.AddressMaxLength, MinimumLength = 5)]
    public string? Address { get; init; }

    /// <summary>Idioma de los correos al titular.</summary>
    [Required]
    [RegularExpression("^(es|en)$")]
    public string? LanguageCode { get; init; }

    [Required]
    [StringLength(ContractChange.NoteMaxLength)]
    public string? Note { get; init; }

    [Required]
    public int? RowVersion { get; init; }
}

/// <summary>
/// POST ~/management/contracts/{contractNumber}/status-changes: suspende o reactiva, con el motivo. Suspendido no puede
/// comprar; sus pedidos siguen. La baja no se hace aquí.
/// </summary>
public sealed record ChangeContractStatusCommand : Command<ManagedContractDto>, IValidatableObject
{
    /// <summary>El de la ruta.</summary>
    [JsonIgnore]
    public string ContractNumber { get; init; } = string.Empty;

    [Required]
    public ContractStatus? TargetStatus { get; init; }

    [Required]
    [StringLength(ContractChange.NoteMaxLength)]
    public string? Reason { get; init; }

    [Required]
    public int? RowVersion { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (TargetStatus is not (ContractStatus.Active or ContractStatus.Suspended))
        {
            yield return new ValidationResult("A contract can only be suspended or reactivated.", [nameof(TargetStatus)]);
        }
    }
}

public sealed class GetManagedContractQueryHandler(ManagedContractAccess access) : QueryHandler<GetManagedContractQuery, ManagedContractDto>
{
    public override async Task<ManagedContractDto> Handle(GetManagedContractQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return await access.Read(query.ContractNumber, cancellationToken);
    }
}

public sealed class UpdateContractCommandHandler(
    IUnitOfWork unitOfWork,
    IMunicipalityRepository municipalities,
    ManagedContractAccess access) : CommandHandler<UpdateContractCommand, ManagedContractDto>(unitOfWork)
{
    public override async Task<ManagedContractDto> Handle(UpdateContractCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var contract = await access.GetForChange(command.ContractNumber, command.RowVersion!.Value, cancellationToken);
        if (command.MunicipalityId is { } municipalityId
            && municipalityId != contract.MunicipalityId
            && !(await municipalities.GetById(municipalityId, cancellationToken)).IsActive)
        {
            throw new ComgasException(ComgasErrors.MunicipalityNotActive, "There is no service in the municipality yet.");
        }

        var details = new ContractDetails(
            command.HolderFullName!,
            command.NationalId is null ? null : ContractInput.NationalIdFrom(command.NationalId),
            command.Phone is null ? null : ContractInput.PhoneFrom(command.Phone),
            command.Email!,
            command.MunicipalityId,
            command.Address,
            command.LanguageCode);
        contract.Correct(details, command.Note!);
        await UnitOfWork.CommitAsync(cancellationToken);
        return await access.Read(command.ContractNumber, cancellationToken);
    }
}

public sealed class ChangeContractStatusCommandHandler(
    IUnitOfWork unitOfWork,
    ManagedContractAccess access) : CommandHandler<ChangeContractStatusCommand, ManagedContractDto>(unitOfWork)
{
    public override async Task<ManagedContractDto> Handle(ChangeContractStatusCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var contract = await access.GetForChange(command.ContractNumber, command.RowVersion!.Value, cancellationToken);
        contract.ChangeStatus(command.TargetStatus!.Value, command.Reason!);
        await UnitOfWork.CommitAsync(cancellationToken);
        return await access.Read(command.ContractNumber, cancellationToken);
    }
}

/// <summary>Un gestor solo ve y cambia los contratos con algún pedido en sus puntos: los demás, 404.</summary>
public sealed class ManagedContractAccess(IContractRepository contracts, IManagedContractReadRepository readContracts, ManagedOrderAccess orders)
{
    public async Task<ManagedContractDto> Read(string contractNumber, CancellationToken cancellationToken) =>
        (ContractNumber.TryParse(contractNumber, out var number)
            ? await readContracts.Find(number, await orders.GetPickupPointLimit(cancellationToken), cancellationToken)
            : null)
        ?? throw new NotFoundException(nameof(Contract), contractNumber);

    /// <summary>404 si no existe o no lo ve; 409 si alguien lo cambió después de abrir la ficha.</summary>
    public async Task<Contract> GetForChange(string contractNumber, int rowVersion, CancellationToken cancellationToken)
    {
        var shown = await Read(contractNumber, cancellationToken);
        return shown.RowVersion == rowVersion
            ? (await contracts.FindByNumber(ContractNumber.Parse(shown.ContractNumber), cancellationToken))!
            : throw new ConcurrentUpdateException(nameof(Contract), contractNumber);
    }
}
