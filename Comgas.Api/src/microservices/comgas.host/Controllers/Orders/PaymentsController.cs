using Comgas.Application.Business.Payments;
using Comgas.Application.Business.Payments.Commands;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Comgas.Host.Controllers.Orders;

/// <summary>Pago de un pedido (HU-07): ir a la pasarela y recibir su notificación firmada.</summary>
[AllowAnonymous]
public sealed class PaymentsController(ICommandSender commandSender, IQuerySender querySender) : ComgasController(commandSender, querySender)
{
    public const string AccessTokenHeader = "X-Order-Access-Token";

    [HttpPost("~/orders/{reservationCode}/payments")]
    [ProducesResponseType<PaymentRedirectDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Start(string reservationCode, [FromHeader(Name = AccessTokenHeader)] string? accessToken, CancellationToken cancellationToken)
    {
        var redirect = await CommandSender.Send(new StartOrderPaymentCommand(reservationCode, accessToken), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, redirect);
    }

    /// <summary>De servidor a servidor: sin token antiforgery, con la firma de la pasarela.</summary>
    [HttpPost("~/payment-notifications")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Notify(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync(cancellationToken);
        var headers = Request.Headers.ToDictionary(header => header.Key, header => header.Value.ToString(), StringComparer.OrdinalIgnoreCase);
        await CommandSender.Send(new ConfirmPaymentCommand(body, headers), cancellationToken);
        return Ok();
    }
}
