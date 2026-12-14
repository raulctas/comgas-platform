namespace Comgas.Domain.Orders;

/// <summary>Estado del pedido (Transiciones de estado del pedido).</summary>
public enum OrderStatus : byte
{
    Placed = 1,
    Paid = 2,
    InWarehouse = 3,
    ReadyForPickup = 4,
    Delivered = 5,
    Incident = 6,
    Cancelled = 7,
    Refunded = 8,
}
