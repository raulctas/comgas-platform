using System.ComponentModel.DataAnnotations;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.Domain.Contracts;

namespace Comgas.Application.Business.Contracts.Commands.CreateContract;

/// <summary>
/// POST ~/contracts (HU-03, HU-04): alta anónima de un contrato. La misma clave de idempotencia devuelve el mismo contrato;
/// el campo trampa Website relleno no crea nada.
/// </summary>
public sealed record CreateContractCommand : Command<ContractCreatedDto>, IValidatableObject
{
    public CustomerSegment Segment { get; init; }

    public BusinessType? BusinessType { get; init; }

    [StringLength(Contract.BusinessNameMaxLength, MinimumLength = 2)]
    public string? BusinessName { get; init; }

    [StringLength(Contract.TaxIdMaxLength)]
    public string? TaxId { get; init; }

    [Required]
    [StringLength(Contract.HolderFullNameMaxLength, MinimumLength = Contract.HolderFullNameMinLength)]
    public string HolderFullName { get; init; } = string.Empty;

    [Required]
    [RegularExpression("^[0-9]{11}$")]
    public string NationalId { get; init; } = string.Empty;

    [Required]
    [StringLength(30)]
    public string Phone { get; init; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(Contract.EmailMaxLength)]
    public string Email { get; init; } = string.Empty;

    public Guid MunicipalityId { get; init; }

    [Required]
    [StringLength(Contract.AddressMaxLength, MinimumLength = 5)]
    public string Address { get; init; } = string.Empty;

    [Required]
    [RegularExpression("^(es|en)$")]
    public string LanguageCode { get; init; } = "es";

    public bool AcceptsTerms { get; init; }

    public bool AcceptsPrivacy { get; init; }

    /// <summary>Campo trampa: las personas no lo ven y lo dejan vacío.</summary>
    public string? Website { get; init; }

    public Guid IdempotencyKey { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MunicipalityId == Guid.Empty)
        {
            yield return new ValidationResult("The municipality is required.", [nameof(MunicipalityId)]);
        }

        if (IdempotencyKey == Guid.Empty)
        {
            yield return new ValidationResult("The idempotency key is required.", [nameof(IdempotencyKey)]);
        }
    }
}
