using System.ComponentModel.DataAnnotations;
using Comgas.BuildingBlocks.Application.Messaging;

namespace Comgas.Application.Business.Orders.Commands.PlaceOrder;

/// <summary>
/// POST ~/orders (HU-06): solo un cliente con el correo confirmado y un contrato de su cuenta. Con las líneas, el punto,
/// quién paga y, si no recoge el titular, quién recoge.
/// </summary>
public sealed record PlaceOrderCommand : Command<PlacedOrderDto>, IValidatableObject
{
    [Required]
    public string ContractNumber { get; init; } = string.Empty;

    public Guid PickupPointId { get; init; }

    [Required]
    [MinLength(1)]
    [MaxLength(3)]
    public IReadOnlyList<OrderLineInput> Lines { get; init; } = [];

    [Required]
    public PayerInput Payer { get; init; } = new();

    /// <summary>Persona autorizada a recoger. Sin ella, recoge el titular del contrato.</summary>
    public PickupPersonInput? Pickup { get; init; }

    [Required]
    [RegularExpression("^(es|en)$")]
    public string LanguageCode { get; init; } = "es";

    public bool AcceptsTerms { get; init; }

    public Guid IdempotencyKey { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!AcceptsTerms)
        {
            yield return new ValidationResult("The terms of sale must be accepted.", [nameof(AcceptsTerms)]);
        }

        if (IdempotencyKey == Guid.Empty)
        {
            yield return new ValidationResult("The idempotency key is required.", [nameof(IdempotencyKey)]);
        }

        if (Lines.Select(line => line.ProductId).Distinct().Count() != Lines.Count)
        {
            yield return new ValidationResult("Each product goes in one line.", [nameof(Lines)]);
        }
    }
}

public sealed record OrderLineInput
{
    public Guid ProductId { get; init; }

    [Range(1, 10)]
    public int ItemsQuantity { get; init; }
}

public sealed record PayerInput
{
    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string FullName { get; init; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; init; } = string.Empty;

    [StringLength(30)]
    public string? Phone { get; init; }

    [Required]
    [StringLength(2, MinimumLength = 2)]
    public string CountryId { get; init; } = string.Empty;
}

public sealed record PickupPersonInput
{
    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string FullName { get; init; } = string.Empty;

    [Required]
    [RegularExpression("^[0-9]{11}$")]
    public string NationalId { get; init; } = string.Empty;
}
