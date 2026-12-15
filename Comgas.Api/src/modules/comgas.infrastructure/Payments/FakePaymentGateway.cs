using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Comgas.Application.Business.Payments;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain;
using Comgas.Domain.Common;
using Comgas.Domain.Payments;
using Microsoft.Extensions.Options;

namespace Comgas.Infrastructure.Payments;

/// <summary>Sección PaymentGateway: qué pasarela se usa y, en la falsa, su secreto y dónde está su página.</summary>
public sealed class PaymentGatewayOptions
{
    public const string SectionName = "PaymentGateway";

    public PaymentProvider Provider { get; set; } = PaymentProvider.Fake;

    /// <summary>Secreto de la firma HMAC-SHA256 de las notificaciones de la pasarela falsa.</summary>
    public string FakeSecret { get; set; } = "comgas-fake-gateway-secret";

    /// <summary>Dirección pública de la API, donde está la página de la pasarela falsa (~/fake-gateway).</summary>
    public string FakePageBaseUrl { get; set; } = "http://localhost:5080";
}

/// <summary>Cuerpo de la notificación de la pasarela falsa.</summary>
public sealed record FakeGatewayNotification(Guid PaymentId, bool Succeeded, string Reference, decimal Amount, string CurrencyId);

/// <summary>
/// Pasarela falsa para desarrollar y probar: su página (~/fake-gateway/{paymentId}) deja aprobar o rechazar el pago y
/// notifica el resultado con una firma HMAC-SHA256 en la cabecera X-Fake-Signature, como haría una pasarela real.
/// </summary>
public sealed class FakePaymentGateway(IOptions<PaymentGatewayOptions> options) : IPaymentGateway
{
    public const string SignatureHeader = "X-Fake-Signature";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public PaymentProvider Provider => PaymentProvider.Fake;

    public Task<PaymentRedirectDto> Start(PaymentStartRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var query = string.Create(
            CultureInfo.InvariantCulture,
            $"amount={request.Amount.Amount:0.00}&currency={request.Amount.CurrencyId}&reservationCode={request.ReservationCode}&returnUrl={Uri.EscapeDataString(request.ReturnUrl)}");
        var url = $"{options.Value.FakePageBaseUrl.TrimEnd('/')}/fake-gateway/{request.PaymentId}?{query}";
        return Task.FromResult(new PaymentRedirectDto(request.PaymentId, "GET", url, new Dictionary<string, string>()));
    }

    public PaymentNotification ReadNotification(string body, IReadOnlyDictionary<string, string> headers)
    {
        ArgumentNullException.ThrowIfNull(body);
        ArgumentNullException.ThrowIfNull(headers);
        var signature = headers.FirstOrDefault(header => string.Equals(header.Key, SignatureHeader, StringComparison.OrdinalIgnoreCase)).Value;
        if (signature is null || !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Sign(body)), Encoding.ASCII.GetBytes(signature)))
        {
            throw new ComgasException(ComgasErrors.InvalidSignature, "The notification signature is not valid.");
        }

        var notification = JsonSerializer.Deserialize<FakeGatewayNotification>(body, Json)
            ?? throw new ComgasException(ComgasErrors.PaymentGatewayError, "The notification is empty.");
        return new PaymentNotification(notification.PaymentId, notification.Succeeded, notification.Reference, new Money(notification.Amount, notification.CurrencyId), body);
    }

    /// <summary>Notificación firmada, como la enviaría la pasarela (la usa su página).</summary>
    public (string Body, string Signature) Notify(FakeGatewayNotification notification)
    {
        var body = JsonSerializer.Serialize(notification, Json);
        return (body, Sign(body));
    }

    private string Sign(string body) =>
        Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(options.Value.FakeSecret), Encoding.UTF8.GetBytes(body)));
}
