using Comgas.Domain.Common;
using Comgas.Domain.Payments;

namespace Comgas.Application.Business.Payments;

/// <summary>
/// La pasarela de pago: un adaptador por proveedor. El navegador va a la página del proveedor y el resultado llega aparte,
/// en una notificación firmada.
/// </summary>
public interface IPaymentGateway
{
    PaymentProvider Provider { get; }

    /// <summary>Si se puede pagar en este entorno. Sin pasarela configurada, «Pagar» sigue desactivado.</summary>
    bool IsAvailable { get; }

    /// <summary>Adónde mandar al pagador para pagar.</summary>
    Task<PaymentRedirectDto> Start(Payment payment, string reservationCode, CancellationToken cancellationToken);

    /// <summary>Comprueba la firma y lee la notificación; InvalidSignature si no es de la pasarela.</summary>
    PaymentNotification ReadNotification(string body, IReadOnlyDictionary<string, string> headers);
}

/// <param name="Url">La página de pago: absoluta, o una ruta de la propia web en la pasarela simulada.</param>
public sealed record PaymentRedirectDto(string Url);

/// <param name="Raw">La notificación tal cual, para guardarla.</param>
public sealed record PaymentNotification(Guid PaymentId, bool Succeeded, string Reference, Money Amount, string Raw);
