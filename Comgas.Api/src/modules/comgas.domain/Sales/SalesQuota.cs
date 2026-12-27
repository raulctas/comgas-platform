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

    public SalesQuota(Guid pickupPointId, Guid productId, int availableQuantity, DateOnly? backOnSaleOn = null)
    {
        CheckQuantity(availableQuantity);
        PickupPointId = pickupPointId;
        ProductId = productId;
        AvailableQuantity = availableQuantity;
        BackOnSaleOn = availableQuantity == 0 ? backOnSaleOn : null;
        _changes.Add(new SalesQuotaChange(Id, null, availableQuantity, BackOnSaleOn));
    }

    public Guid PickupPointId { get; private set; }

    public Guid ProductId { get; private set; }

    public int AvailableQuantity { get; private set; }

    /// <summary>Agotado: el día que se prevé volver a venderlo, para decírselo al cliente. No abre la venta: hace falta poner cupo.</summary>
    public DateOnly? BackOnSaleOn { get; private set; }

    public int RowVersion { get; private set; }

    public IReadOnlyList<SalesQuotaChange> Changes => _changes;

    /// <summary>La fecha solo se guarda si no queda nada: con unidades a la venta no hace falta.</summary>
    public void ChangeTo(int availableQuantity, DateOnly? backOnSaleOn = null)
    {
        CheckQuantity(availableQuantity);
        var newDate = availableQuantity == 0 ? backOnSaleOn : null;
        if (availableQuantity == AvailableQuantity && newDate == BackOnSaleOn)
        {
            return;
        }

        _changes.Add(new SalesQuotaChange(Id, AvailableQuantity, availableQuantity, newDate));
        AvailableQuantity = availableQuantity;
        BackOnSaleOn = newDate;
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

    internal SalesQuotaChange(Guid salesQuotaId, int? quantityFrom, int quantityTo, DateOnly? backOnSaleOn)
    {
        SalesQuotaId = salesQuotaId;
        QuantityFrom = quantityFrom;
        QuantityTo = quantityTo;
        BackOnSaleOn = backOnSaleOn;
    }

    public Guid SalesQuotaId { get; private set; }

    /// <summary>null la primera vez.</summary>
    public int? QuantityFrom { get; private set; }

    public int QuantityTo { get; private set; }

    /// <summary>La fecha de vuelta que quedó puesta.</summary>
    public DateOnly? BackOnSaleOn { get; private set; }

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
