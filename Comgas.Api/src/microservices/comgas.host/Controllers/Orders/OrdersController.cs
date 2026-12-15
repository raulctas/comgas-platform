using Comgas.Application.Business.Orders;
using Comgas.Application.Business.Orders.Commands.PlaceOrder;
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
}
