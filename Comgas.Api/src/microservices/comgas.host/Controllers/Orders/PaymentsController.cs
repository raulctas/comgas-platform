using Comgas.Application.Business.Payments;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Comgas.BuildingBlocks.Host.RateLimiting;
using Comgas.Infrastructure.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Comgas.Host.Controllers.Orders;

/// <summary>Pago de un pedido (HU-07): ir a la pasarela y recibir su notificación firmada.</summary>
[AllowAnonymous]
public sealed class PaymentsController(ICommandSender commandSender, IQuerySender querySender, FakePayments fakePayments)
    : ComgasController(commandSender, querySender)
{
    /// <summary>Con la sesión de quien lo compró o con el token de acceso del pedido.</summary>
    [HttpPost("~/orders/{reservationCode}/payments")]
    [EnableRateLimiting(RateLimitPolicies.PublicForms)]
    [ProducesResponseType<PaymentRedirectDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Start(string reservationCode, [FromHeader(Name = "X-Order-Access-Token")] string? accessToken, CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created, await CommandSender.Send(new StartOrderPaymentCommand(reservationCode, accessToken), cancellationToken));

    /// <summary>De servidor a servidor: sin token antiforgery, con la firma de la pasarela.</summary>
    [HttpPost("~/payment-notifications")]
    [IgnoreAntiforgeryToken]
    [RequestSizeLimit(64 * 1024)]
    public async Task<IActionResult> Notify(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync(cancellationToken);
        var headers = Request.Headers.ToDictionary(header => header.Key, header => header.Value.ToString(), StringComparer.OrdinalIgnoreCase);
        await CommandSender.Send(new ConfirmPaymentCommand(body, headers), cancellationToken);
        return Ok();
    }

    /// <summary>La página de la pasarela simulada: aprobar o rechazar el pago. 404 si aquí no se usa.</summary>
    [HttpPut("~/fake-payments/{paymentId:guid}/result")]
    public async Task<IActionResult> CompleteFake(Guid paymentId, FakePaymentResultForm form, CancellationToken cancellationToken)
    {
        await fakePayments.CompleteAsync(paymentId, form.Succeeded, cancellationToken);
        return NoContent();
    }
}

public sealed record FakePaymentResultForm(bool Succeeded);
