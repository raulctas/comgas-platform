using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Comgas.Application.Business.Payments;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain;
using Comgas.Domain.Common;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;
using Microsoft.Extensions.Options;

namespace Comgas.Infrastructure.Payments;

/// <summary>Sección PaymentGateway: qué pasarela se usa. Sin ella no se puede pagar.</summary>
public sealed class PaymentGatewayOptions
{
    public const string SectionName = "PaymentGateway";

    public PaymentProvider? Provider { get; set; }

    /// <summary>
    /// El correo de la única cuenta que puede pagar con la pasarela simulada donde no está disponible para todos, también
    /// en producción. Sus pedidos quedan marcados como prueba. Vacío: nadie.
    /// </summary>
    public string? TestAccountEmail { get; set; }
}

/// <summary>
/// Pasarela simulada para probar la compra sin cobrar nada: la web enseña una página para aprobar o rechazar el pago
/// (/test-payment) y el resultado llega con una firma, como en una pasarela real. En producción nunca está disponible para
/// todos, aunque se configure (AddComgasPayments): solo para la cuenta de prueba, si la hay.
/// </summary>
public sealed class FakePaymentGateway(IOptions<PaymentGatewayOptions> options) : IPaymentGateway
{
    public const string SignatureHeader = "X-Fake-Signature";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Quien firma y quien comprueba es este mismo proceso: la clave no sale de aquí.</summary>
    private readonly byte[] _key = RandomNumberGenerator.GetBytes(32);

    public PaymentProvider Provider => PaymentProvider.Fake;

    public bool IsAvailable => options.Value.Provider == PaymentProvider.Fake;

    public string? TestAccountEmail => IsAvailable || string.IsNullOrWhiteSpace(options.Value.TestAccountEmail) ? null : options.Value.TestAccountEmail;

    public Task<PaymentRedirectDto> Start(Payment payment, string reservationCode, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(payment);
        return Task.FromResult(new PaymentRedirectDto(string.Create(
            CultureInfo.InvariantCulture,
            $"/test-payment/{payment.Id}?order={reservationCode}&amount={payment.Amount.Amount:0.00}&currency={payment.Amount.CurrencyId}")));
    }

    /// <summary>Siempre lo acepta.</summary>
    public Task<RefundResult> Refund(Payment refund, string chargeReference, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(refund);
        var reference = $"FAKE-R-{refund.Id:N}";
        return Task.FromResult(new RefundResult(true, reference, JsonSerializer.Serialize(new { reference, chargeReference }, Json)));
    }

    public PaymentNotification ReadNotification(string body, IReadOnlyDictionary<string, string> headers)
    {
        ArgumentNullException.ThrowIfNull(body);
        ArgumentNullException.ThrowIfNull(headers);
        var signature = headers.GetValueOrDefault(SignatureHeader, string.Empty);
        if (!(IsAvailable || TestAccountEmail is not null) || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Sign(body)), Encoding.UTF8.GetBytes(signature)))
        {
            throw new ComgasException(ComgasErrors.InvalidSignature, "The notification signature is not valid.");
        }

        var result = JsonSerializer.Deserialize<FakeResult>(body, Json)!;
        return new PaymentNotification(result.PaymentId, result.Succeeded, result.Reference, new Money(result.Amount, result.CurrencyId), body);
    }

    /// <summary>La notificación firmada que enviaría la pasarela.</summary>
    public ConfirmPaymentCommand Notify(Payment payment, bool succeeded)
    {
        ArgumentNullException.ThrowIfNull(payment);
        var body = JsonSerializer.Serialize(new FakeResult(payment.Id, succeeded, $"FAKE-{payment.Id:N}", payment.Amount.Amount, payment.Amount.CurrencyId), Json);
        return new ConfirmPaymentCommand(body, new Dictionary<string, string> { [SignatureHeader] = Sign(body) });
    }

    private string Sign(string body) => Convert.ToHexString(HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(body)));

    private sealed record FakeResult(Guid PaymentId, bool Succeeded, string Reference, decimal Amount, string CurrencyId);
}

/// <summary>Lo que hace la página de la pasarela simulada al aprobar o rechazar. Para quien no puede usarla, el pago no existe.</summary>
public sealed class FakePayments(
    FakePaymentGateway gateway,
    PaymentAvailability availability,
    IPaymentRepository payments,
    IOrderRepository orders,
    ICommandSender commandSender)
{
    public async Task CompleteAsync(Guid paymentId, bool succeeded, CancellationToken cancellationToken)
    {
        var payment = await payments.GetById(paymentId, cancellationToken);
        if (!await availability.IsAvailableFor(await orders.GetById(payment.OrderId, cancellationToken), cancellationToken))
        {
            throw new NotFoundException(nameof(Payment), paymentId);
        }

        await commandSender.Send(gateway.Notify(payment, succeeded), cancellationToken);
    }
}
