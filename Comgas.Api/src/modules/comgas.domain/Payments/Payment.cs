using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain.Common;

namespace Comgas.Domain.Payments;

/// <summary>
/// Un intento de cobro (o un reembolso) de un pedido en la pasarela. Solo la notificación firmada de la pasarela lo da por
/// cobrado; la vuelta del navegador no cuenta.
/// </summary>
public sealed class Payment : AggregateRoot
{
    public const int ProviderReferenceMaxLength = 100;

    /// <summary>Para EF Core.</summary>
    private Payment()
    {
        Amount = Money.Dollars(0);
    }

    private Payment(Guid orderId, PaymentKind kind, PaymentProvider provider, Money amount)
    {
        OrderId = orderId;
        Kind = kind;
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

    /// <summary>Cobro del total del pedido.</summary>
    public static Payment Start(Guid orderId, Money total, PaymentProvider provider)
    {
        ArgumentNullException.ThrowIfNull(total);
        return new Payment(orderId, PaymentKind.Payment, provider, total);
    }

    /// <summary>
    /// Cobro confirmado por la pasarela: importe y divisa iguales a los esperados. Si ya estaba confirmado con la misma
    /// referencia no hace nada y devuelve false (la pasarela puede repetir la notificación).
    /// </summary>
    public bool Succeed(string reference, Money amount, string notification, DateTime completedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);
        ArgumentNullException.ThrowIfNull(amount);
        if (Status == PaymentStatus.Succeeded && ProviderReference == reference)
        {
            return false;
        }

        if (Status != PaymentStatus.Pending)
        {
            throw new ConflictException(ComgasErrors.PaymentAlreadyCompleted, "The payment is already completed.");
        }

        if (amount != Amount)
        {
            throw new ComgasException(ComgasErrors.PaymentAmountMismatch, $"Expected {Amount}, received {amount}.");
        }

        Status = PaymentStatus.Succeeded;
        ProviderReference = reference;
        ProviderNotification = notification;
        CompletedAt = completedAt;
        return true;
    }

    /// <summary>La pasarela rechaza el cobro. Devuelve false si ya estaba rechazado.</summary>
    public bool Fail(string? reference, string notification, DateTime completedAt)
    {
        if (Status == PaymentStatus.Failed)
        {
            return false;
        }

        if (Status != PaymentStatus.Pending)
        {
            throw new ConflictException(ComgasErrors.PaymentAlreadyCompleted, "The payment is already completed.");
        }

        Status = PaymentStatus.Failed;
        ProviderReference = reference;
        ProviderNotification = notification;
        CompletedAt = completedAt;
        return true;
    }
}

public interface IPaymentRepository : IRepository<Payment>
{
    /// <summary>Referencia de la pasarela del cobro confirmado de un pedido.</summary>
    Task<string?> FindSucceededReference(Guid orderId, CancellationToken cancellationToken);
}
