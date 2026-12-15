using Comgas.Application.Business.Orders;
using Comgas.Application.Business.Orders.Commands;
using Comgas.Application.Business.Orders.Commands.PlaceOrder;
using Comgas.Application.Business.Orders.Queries;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Comgas.BuildingBlocks.Host.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Comgas.Host.Controllers.Orders;

/// <summary>Compra (HU-06): sin sesión o con la cuenta opcional.</summary>
public sealed class OrdersController(ICommandSender commandSender, IQuerySender querySender) : ComgasController(commandSender, querySender)
{
    [HttpPost("~/orders")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.PublicForms)]
    [ProducesResponseType<PlacedOrderDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Place(PlaceOrderCommand command, CancellationToken cancellationToken)
    {
        var placed = await CommandSender.Send(command, cancellationToken);
        return Created(new Uri($"/orders/{placed.ReservationCode}", UriKind.Relative), placed);
    }

    /// <summary>Seguimiento (HU-10): con el token del enlace o la cuenta que compró.</summary>
    [HttpGet("~/orders/{reservationCode}")]
    [AllowAnonymous]
    public Task<OrderDetailDto> Get(string reservationCode, [FromHeader(Name = PaymentsController.AccessTokenHeader)] string? accessToken, CancellationToken cancellationToken) =>
        QuerySender.Send(new GetOrderByReservationCodeQuery(reservationCode, accessToken), cancellationToken);

    [HttpGet("~/orders/{reservationCode}/pickup-code")]
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<PickupCodeDto> GetPickupCode(string reservationCode, [FromHeader(Name = PaymentsController.AccessTokenHeader)] string? accessToken, CancellationToken cancellationToken) =>
        QuerySender.Send(new GetOrderPickupCodeQuery(reservationCode, accessToken), cancellationToken);

    /// <summary>Factura en PDF; 404 hasta que la DGII la acepta.</summary>
    [HttpGet("~/orders/{reservationCode}/invoice")]
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Produces(Application.Business.Invoices.InvoiceFileDto.ContentType)]
    public async Task<IActionResult> GetInvoice(string reservationCode, [FromHeader(Name = PaymentsController.AccessTokenHeader)] string? accessToken, CancellationToken cancellationToken)
    {
        var file = await QuerySender.Send(new Application.Business.Invoices.GetOrderInvoiceQuery(reservationCode, accessToken), cancellationToken);
        return File(file.Content, Application.Business.Invoices.InvoiceFileDto.ContentType, file.FileName);
    }

    /// <summary>Enlace nuevo por correo; 204 siempre, cuadren o no los datos.</summary>
    [HttpPost("~/orders/access-links")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.PublicForms)]
    public async Task<IActionResult> ResendAccessLink(ResendOrderAccessLinkCommand command, CancellationToken cancellationToken)
    {
        await CommandSender.Send(command, cancellationToken);
        return NoContent();
    }
}
