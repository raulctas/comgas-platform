using System.Globalization;
using System.Net;
using Comgas.Application.Business.Payments.Commands;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Comgas.Infrastructure.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Comgas.Host.Controllers.Orders;

/// <summary>
/// Página de la pasarela falsa (PaymentGateway:Provider = Fake): aprobar o rechazar el pago. Notifica el resultado con
/// firma, como una pasarela real, y devuelve el navegador a la página del pedido. No existe con una pasarela real.
/// </summary>
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class FakeGatewayController(ICommandSender commandSender, IQuerySender querySender, FakePaymentGateway gateway)
    : ComgasController(commandSender, querySender)
{
    [HttpGet("~/fake-gateway/{paymentId:guid}")]
    public ContentResult Page(Guid paymentId, decimal amount, string currency, string reservationCode, string returnUrl)
    {
        string Form(string action, string label) =>
            $"""<form method="post" action="/fake-gateway/{paymentId}/{action}"><input type="hidden" name="amount" value="{amount.ToString("0.00", CultureInfo.InvariantCulture)}"><input type="hidden" name="currency" value="{WebUtility.HtmlEncode(currency)}"><input type="hidden" name="returnUrl" value="{WebUtility.HtmlEncode(returnUrl)}"><button type="submit">{label}</button></form>""";
        var html = $"""
            <!DOCTYPE html><html lang="es"><head><meta charset="utf-8"><title>Pasarela de prueba</title></head>
            <body style="font-family:sans-serif;max-width:420px;margin:48px auto">
            <h1>Pasarela de prueba</h1>
            <p>Pedido <strong>{WebUtility.HtmlEncode(reservationCode)}</strong>: {amount.ToString("0.00", CultureInfo.InvariantCulture)} {WebUtility.HtmlEncode(currency)}</p>
            <p>No se cobra nada: elige el resultado.</p>
            {Form("approve", "Aprobar el pago")}
            {Form("reject", "Rechazar el pago")}
            </body></html>
            """;
        return Content(html, "text/html; charset=utf-8");
    }

    [HttpPost("~/fake-gateway/{paymentId:guid}/{result:regex(^(approve|reject)$)}")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Complete(Guid paymentId, string result, [FromForm] decimal amount, [FromForm] string currency, [FromForm] string returnUrl, CancellationToken cancellationToken)
    {
        var approved = result == "approve";
        var (body, signature) = gateway.Notify(new FakeGatewayNotification(paymentId, approved, $"FAKE-{Guid.NewGuid():N}", amount, currency));
        await CommandSender.Send(new ConfirmPaymentCommand(body, new Dictionary<string, string> { [FakePaymentGateway.SignatureHeader] = signature }), cancellationToken);
        var separator = returnUrl.Contains('?', StringComparison.Ordinal) ? '&' : '?';
        return Redirect($"{returnUrl}{separator}payment={(approved ? "ok" : "failed")}");
    }
}
