namespace Comgas.Domain.Orders;

/// <summary>Tipo de evento del historial del pedido.</summary>
public enum OrderEventType : byte
{
    StatusChanged = 1,
    Note = 2,
    PickupPointChanged = 3,
    NotCollected = 4,
    ContactAttempt = 5,
    DeliveryRegistered = 6,
    InvoiceIssued = 7,
    AccessLinkResent = 8,
    Refund = 9,
    CylinderReplaced = 10,
}
