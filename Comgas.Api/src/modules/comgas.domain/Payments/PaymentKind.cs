namespace Comgas.Domain.Payments;

/// <summary>Cobro o reembolso.</summary>
public enum PaymentKind : byte
{
    Payment = 1,
    Refund = 2,
}
