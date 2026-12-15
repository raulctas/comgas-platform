using Comgas.Domain.Common;

namespace Comgas.Application.Business.Payments;

/// <summary>
/// La pasarela de pago (Pasarela de pago): un adaptador por proveedor. El navegador va a la página del proveedor y el
/// resultado llega por una notificación firmada de servidor a servidor.
/// </summary>
public interface IPaymentGateway
{
    Domain.Payments.PaymentProvider Provider { get; }

    /// <summary>Adónde mandar al pagador para pagar.</summary>
    Task<PaymentRedirectDto> Start(PaymentStartRequest request, CancellationToken cancellationToken);

    /// <summary>Comprueba la firma y lee la notificación; lanza InvalidSignature si no es de la pasarela.</summary>
    PaymentNotification ReadNotification(string body, IReadOnlyDictionary<string, string> headers);
}

/// <param name="PaymentId">Referencia propia del comercio en la operación.</param>
/// <param name="ReturnUrl">Adónde vuelve el navegador (la página del pedido); no confirma nada.</param>
public sealed record PaymentStartRequest(Guid PaymentId, string ReservationCode, Money Amount, string LanguageCode, string ReturnUrl);

/// <param name="Method">GET o POST.</param>
/// <param name="FormFields">Campos del formulario si el método es POST.</param>
public sealed record PaymentRedirectDto(Guid PaymentId, string Method, string Url, IReadOnlyDictionary<string, string> FormFields);

/// <param name="Succeeded">true si la pasarela cobró; false si lo rechazó.</param>
/// <param name="Raw">La notificación tal cual, para guardarla.</param>
public sealed record PaymentNotification(Guid PaymentId, bool Succeeded, string ProviderReference, Money Amount, string Raw);

/// <summary>Cifra secretos que hay que poder leer después (el QR, el token del enlace de seguimiento), con Data Protection.</summary>
public interface ISecretProtector
{
    string Protect(string secret);

    string Unprotect(string protectedSecret);
}

/// <summary>Enlaces de la web para los correos.</summary>
public interface IOrderLinks
{
    /// <summary>/orders/{código}?t={token}: el enlace de seguimiento del pagador.</summary>
    string TrackingUrl(Domain.Orders.Order order);
}
