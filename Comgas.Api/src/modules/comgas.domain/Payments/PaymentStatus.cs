namespace Comgas.Domain.Payments;

/// <summary>Estado de un pago.</summary>
public enum PaymentStatus : byte
{
    Pending = 1,
    Succeeded = 2,
    Failed = 3,
}
