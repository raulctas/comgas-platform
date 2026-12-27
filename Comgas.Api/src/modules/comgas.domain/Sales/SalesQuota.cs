using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Domain.Persistence;

namespace Comgas.Domain.Sales;

/// <summary>
/// Cupo: cuántas unidades de un producto quedan a la venta en un punto de entrega. Lo pone la dirección. Cada pedido
/// descuenta las suyas al hacerse y las devuelve si se cancela. Sin cupo puesto, el producto no se vende en ese punto.
/// </summary>
public sealed class SalesQuota : AggregateRoot, IHasRowVersion
{
    public const int MaxQuantity = 100_000;

    private readonly List<SalesQuotaChange> _changes = [];

    /// <summary>Para EF Core.</summary>
    private SalesQuota()
    {
    }

    public SalesQuota(Guid pickupPointId, Guid productId, int availableQuantity)
    {
        CheckQuantity(availableQuantity);
        PickupPointId = pickupPointId;
        ProductId = productId;
        AvailableQuantity = availableQuantity;
        _changes.Add(new SalesQuotaChange(Id, null, availableQuantity));
    }

    public Guid PickupPointId { get; private set; }

    public Guid ProductId { get; private set; }

    public int AvailableQuantity { get; private set; }

    public int RowVersion { get; private set; }

    public IReadOnlyList<SalesQuotaChange> Changes => _changes;

    public void ChangeTo(int availableQuantity)
    {
        CheckQuantity(availableQuantity);
        if (availableQuantity == AvailableQuantity)
        {
            return;
        }

        _changes.Add(new SalesQuotaChange(Id, AvailableQuantity, availableQuantity));
        AvailableQuantity = availableQuantity;
    }

    private static void CheckQuantity(int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(quantity);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(quantity, MaxQuantity);
    }
}

/// <summary>Un cambio del cupo hecho a mano; quién y cuándo, en CreatedBy y CreatedAt. Nunca se modifica.</summary>
public sealed class SalesQuotaChange : Entity
{
    /// <summary>Para EF Core.</summary>
    private SalesQuotaChange()
    {
    }

    internal SalesQuotaChange(Guid salesQuotaId, int? quantityFrom, int quantityTo)
    {
        SalesQuotaId = salesQuotaId;
        QuantityFrom = quantityFrom;
        QuantityTo = quantityTo;
    }

    public Guid SalesQuotaId { get; private set; }

    /// <summary>null la primera vez.</summary>
    public int? QuantityFrom { get; private set; }

    public int QuantityTo { get; private set; }

    protected override bool CanBeDeleted => false;
}

public interface ISalesQuotaRepository : IRepository<SalesQuota>
{
    Task<SalesQuota?> FindBy(Guid pickupPointId, Guid productId, CancellationToken cancellationToken);

    /// <summary>
    /// Descuenta esas unidades si quedan bastantes; si no, no toca nada y devuelve false. Comprueba y descuenta a la vez en
    /// la base de datos: dos compras simultáneas nunca se llevan la misma unidad.
    /// </summary>
    Task<bool> TryTake(Guid pickupPointId, Guid productId, int quantity, CancellationToken cancellationToken);

    Task GiveBack(Guid pickupPointId, Guid productId, int quantity, CancellationToken cancellationToken);
}
