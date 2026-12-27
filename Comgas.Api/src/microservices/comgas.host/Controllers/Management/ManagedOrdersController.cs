using Comgas.Application.Business.Orders.Management;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Comgas.BuildingBlocks.Host.RateLimiting;
using Comgas.BuildingBlocks.Host.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Comgas.Host.Controllers.Management;

/// <summary>Pedidos en el panel: listado, ficha completa, cambios de estado, entrega con el código de recogida, notas internas y contactos con el titular (gestores y administradores). La dirección solo consulta.</summary>
[Authorize(Policy = AuthorizationPolicies.OrderReading)]
public sealed class ManagedOrdersController(ICommandSender commandSender, IQuerySender querySender) : ComgasController(commandSender, querySender)
{
    [HttpGet("~/management/orders")]
    public Task<PageDto<ManagedOrderSummaryDto>> GetByFilters([FromQuery] GetOrdersByFiltersQuery query, CancellationToken cancellationToken) =>
        QuerySender.Send(query, cancellationToken);

    [HttpGet("~/management/orders/status-counts")]
    public Task<IReadOnlyList<OrderStatusCountDto>> GetStatusCounts(CancellationToken cancellationToken) =>
        QuerySender.Send(new GetOrderStatusCountsQuery(), cancellationToken);

    [HttpGet("~/management/orders/pickup-points")]
    public Task<IReadOnlyList<OrderPickupPointDto>> GetPickupPoints(CancellationToken cancellationToken) =>
        QuerySender.Send(new GetOrderPickupPointsQuery(), cancellationToken);

    [HttpGet("~/management/orders/{reservationCode}")]
    public Task<ManagedOrderDetailDto> GetByReservationCode(string reservationCode, CancellationToken cancellationToken) =>
        QuerySender.Send(new GetManagedOrderByReservationCodeQuery(reservationCode), cancellationToken);

    [HttpPost("~/management/orders/{reservationCode}/status-changes")]
    [Authorize(Policy = AuthorizationPolicies.Management)]
    public Task<ManagedOrderDetailDto> ChangeStatus(string reservationCode, ChangeOrderStatusCommand command, CancellationToken cancellationToken) =>
        CommandSender.Send(command with { ReservationCode = reservationCode }, cancellationToken);

    [HttpPost("~/management/pickup-codes/verifications")]
    [Authorize(Policy = AuthorizationPolicies.Management)]
    [EnableRateLimiting(RateLimitPolicies.PublicForms)]
    public Task<PickupVerificationDto> VerifyPickupCode(VerifyPickupCodeQuery query, CancellationToken cancellationToken) =>
        QuerySender.Send(query, cancellationToken);

    [HttpPost("~/management/orders/{reservationCode}/deliveries")]
    [Authorize(Policy = AuthorizationPolicies.Management)]
    [EnableRateLimiting(RateLimitPolicies.PublicForms)]
    public Task<ManagedOrderDetailDto> RegisterDelivery(string reservationCode, RegisterOrderDeliveryCommand command, CancellationToken cancellationToken) =>
        CommandSender.Send(command with { ReservationCode = reservationCode }, cancellationToken);

    [HttpPost("~/management/orders/{reservationCode}/cancellations")]
    [Authorize(Policy = AuthorizationPolicies.Management)]
    public Task<ManagedOrderDetailDto> Cancel(string reservationCode, CancelOrderCommand command, CancellationToken cancellationToken) =>
        CommandSender.Send(command with { ReservationCode = reservationCode }, cancellationToken);

    /// <summary>Solo el administrador devuelve dinero.</summary>
    [HttpPost("~/management/orders/{reservationCode}/refunds")]
    [Authorize(Policy = AuthorizationPolicies.Administration)]
    public Task<ManagedOrderDetailDto> Refund(string reservationCode, RefundOrderCommand command, CancellationToken cancellationToken) =>
        CommandSender.Send(command with { ReservationCode = reservationCode }, cancellationToken);

    [HttpPost("~/management/orders/{reservationCode}/cylinder-replacements")]
    [Authorize(Policy = AuthorizationPolicies.Management)]
    public Task<ManagedOrderDetailDto> ReplaceCylinder(string reservationCode, ReplaceDeliveredCylinderCommand command, CancellationToken cancellationToken) =>
        CommandSender.Send(command with { ReservationCode = reservationCode }, cancellationToken);

    [HttpPost("~/management/orders/{reservationCode}/contact-attempts")]
    [Authorize(Policy = AuthorizationPolicies.Management)]
    public Task<ManagedOrderDetailDto> RegisterContactAttempt(string reservationCode, RegisterOrderContactAttemptCommand command, CancellationToken cancellationToken) =>
        CommandSender.Send(command with { ReservationCode = reservationCode }, cancellationToken);

    [HttpPost("~/management/orders/{reservationCode}/notes")]
    [Authorize(Policy = AuthorizationPolicies.Management)]
    public Task<ManagedOrderDetailDto> AddNote(string reservationCode, AddOrderNoteCommand command, CancellationToken cancellationToken) =>
        CommandSender.Send(command with { ReservationCode = reservationCode }, cancellationToken);
}
