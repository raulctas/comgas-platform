using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.Domain.Common;

namespace Comgas.Domain.Products;

/// <summary>Un cambio de precio o de disponibilidad; quién y cuándo, en CreatedBy y CreatedAt. Nunca se modifica.</summary>
public sealed class ProductChange : Entity
{
    /// <summary>Para EF Core.</summary>
    private ProductChange()
    {
    }

    private ProductChange(Guid productId) => ProductId = productId;

    public Guid ProductId { get; private set; }

    public decimal? PriceFromAmount { get; private set; }

    public decimal? PriceToAmount { get; private set; }

    /// <summary>La divisa de los dos importes; null si no cambió el precio.</summary>
    public string? CurrencyId { get; private set; }

    /// <summary>true, volvió a venderse; false, dejó de venderse; null si no cambió.</summary>
    public bool? IsActiveTo { get; private set; }

    protected override bool CanBeDeleted => false;

    internal static ProductChange OfPrice(Guid productId, Money from, Money to) =>
        new(productId) { PriceFromAmount = from.Amount, PriceToAmount = to.Amount, CurrencyId = to.CurrencyId };

    internal static ProductChange OfAvailability(Guid productId, bool isActive) => new(productId) { IsActiveTo = isActive };
}
