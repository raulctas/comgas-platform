using Comgas.Application.Business.Orders;
using Comgas.Application.Business.Orders.Commands.PlaceOrder;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Comgas.BuildingBlocks.Host.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Comgas.Host.Controllers.Orders;

/// <summary>Compra (HU-06) y «Mis pedidos»: la compra exige la cuenta de un cliente con el correo confirmado.</summary>
public sealed class OrdersController(ICommandSender commandSender, IQuerySender querySender) : ComgasController(commandSender, querySender)
{
    [HttpPost("~/orders")]
    [Authorize(Roles = "Customer")]
    [EnableRateLimiting(RateLimitPolicies.PublicForms)]
    [ProducesResponseType<PlacedOrderDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Place(PlaceOrderCommand command, CancellationToken cancellationToken)
    {
        var placed = await CommandSender.Send(command, cancellationToken);
        return Created(new Uri($"/orders/{placed.ReservationCode}", UriKind.Relative), placed);
    }

    [HttpGet("~/orders")]
    [Authorize(Roles = "Customer")]
    public Task<PageDto<OrderSummaryDto>> GetByCustomer([FromQuery] GetOrdersByCustomerQuery query, CancellationToken cancellationToken) =>
        QuerySender.Send(query, cancellationToken);

    /// <summary>Con la sesión de quien lo compró o con el token de acceso del pedido (cabecera X-Order-Access-Token).</summary>
    [HttpGet("~/orders/{reservationCode}")]
    [AllowAnonymous]
    public Task<OrderDetailDto> GetByReservationCode(
        string reservationCode,
        [FromHeader(Name = "X-Order-Access-Token")] string? accessToken,
        CancellationToken cancellationToken) =>
        QuerySender.Send(new GetOrderByReservationCodeQuery(reservationCode, accessToken), cancellationToken);

    /// <summary>El QR de recogida, para los mismos que ven el pedido. Quien lo tiene se lleva el pedido: no se guarda en ninguna caché.</summary>
    [HttpGet("~/orders/{reservationCode}/pickup-code")]
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<PickupCodeDto> GetPickupCode(
        string reservationCode,
        [FromHeader(Name = "X-Order-Access-Token")] string? accessToken,
        CancellationToken cancellationToken) =>
        QuerySender.Send(new GetOrderPickupCodeQuery(reservationCode, accessToken), cancellationToken);
}
