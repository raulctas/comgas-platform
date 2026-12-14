namespace Comgas.Domain.Payments;

/// <summary>Pasarela de pago. Fake es el adaptador falso hasta tener la del cliente (F2-29).</summary>
public enum PaymentProvider : byte
{
    Fake = 1,
}
