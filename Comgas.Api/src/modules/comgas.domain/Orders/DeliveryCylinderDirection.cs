namespace Comgas.Domain.Orders;

/// <summary>Sentido de un cilindro en una entrega.</summary>
public enum DeliveryCylinderDirection : byte
{
    Delivered = 1,
    Returned = 2,
    ReplacementDelivered = 3,
    ReplacementReturned = 4,
}
