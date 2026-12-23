using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain.Common;

namespace Comgas.Domain.Payments;

/// <summary>
/// Un intento de cobro de un pedido en la pasarela. Solo la notificación firmada de la pasarela lo da por cobrado; la
/// vuelta del navegador no cuenta.
/// </summary>
public sealed class Payment : AggregateRoot, IHasRowVersion
{
    public const int ProviderReferenceMaxLength = 100;

    /// <summary>Para EF Core.</summary>
    private Payment()
    {
        Amount = Money.Dollars(0);
    }

    private Payment(Guid orderId, Money amount, PaymentProvider provider)
    {
        OrderId = orderId;
        Kind = PaymentKind.Payment;
        Provider = provider;
        Amount = amount;
        Status = PaymentStatus.Pending;
    }

    public Guid OrderId { get; private set; }

    public PaymentKind Kind { get; private set; }

    public PaymentProvider Provider { get; private set; }

    /// <summary>Referencia de la operación en la pasarela.</summary>
    public string? ProviderReference { get; private set; }

    public Money Amount { get; private set; }

    public PaymentStatus Status { get; private set; }

    /// <summary>La notificación de la pasarela tal cual (JSON), para conciliar.</summary>
    public string? ProviderNotification { get; private set; }

    public DateTime? CompletedAt { get; private set; }

    public int RowVersion { get; private set; }

    /// <summary>Cobro del total del pedido.</summary>
    public static Payment Start(Guid orderId, Money total, PaymentProvider provider)
    {
        ArgumentNullException.ThrowIfNull(total);
        return new Payment(orderId, total, provider);
    }

    /// <summary>
    /// Guarda el resultado que notifica la pasarela. Devuelve false si ya estaba guardado (las pasarelas repiten la
    /// notificación). Otro resultado para el mismo pago, o un importe distinto del esperado, no se acepta.
    /// </summary>
    public bool Complete(bool succeeded, string reference, Money amount, string notification, DateTime at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);
        ArgumentNullException.ThrowIfNull(amount);
        var status = succeeded ? PaymentStatus.Succeeded : PaymentStatus.Failed;
        if (Status == status && ProviderReference == reference)
        {
            return false;
        }

        if (Status != PaymentStatus.Pending)
        {
            throw new ConflictException(ComgasErrors.PaymentAlreadyCompleted, "The payment is already completed.");
        }

        if (amount != Amount)
        {
            throw new ComgasException(ComgasErrors.PaymentAmountMismatch, "The notified amount is not the amount of the order.");
        }

        Status = status;
        ProviderReference = reference;
        ProviderNotification = notification;
        CompletedAt = at;
        return true;
    }
}

public interface IPaymentRepository : IRepository<Payment>;
