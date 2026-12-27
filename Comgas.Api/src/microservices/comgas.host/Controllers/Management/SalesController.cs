using Comgas.Application.Business.Sales;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Comgas.BuildingBlocks.Host.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Comgas.Host.Controllers.Management;

/// <summary>Cupos de venta y ventas por punto (la dirección y los administradores).</summary>
[Authorize(Policy = AuthorizationPolicies.Direction)]
public sealed class SalesController(ICommandSender commandSender, IQuerySender querySender) : ComgasController(commandSender, querySender)
{
    [HttpGet("~/management/sales-quotas")]
    public Task<IReadOnlyList<SalesQuotaDto>> GetQuotas(CancellationToken cancellationToken) =>
        QuerySender.Send(new GetSalesQuotasQuery(), cancellationToken);

    [HttpGet("~/management/sales-quotas/changes")]
    public Task<IReadOnlyList<SalesQuotaChangeDto>> GetQuotaChanges(CancellationToken cancellationToken) =>
        QuerySender.Send(new GetSalesQuotaChangesQuery(), cancellationToken);

    [HttpPut("~/management/sales-quotas/{pickupPointId:guid}/{productId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetQuota(Guid pickupPointId, Guid productId, SetSalesQuotaCommand command, CancellationToken cancellationToken)
    {
        await CommandSender.Send(command with { PickupPointId = pickupPointId, ProductId = productId }, cancellationToken);
        return NoContent();
    }

    [HttpGet("~/management/sales")]
    public Task<IReadOnlyList<PickupPointSalesDto>> GetSales([FromQuery] GetPickupPointSalesQuery query, CancellationToken cancellationToken) =>
        QuerySender.Send(query, cancellationToken);

    [HttpGet("~/management/sales/statistics")]
    public Task<SalesStatisticsDto> GetStatistics([FromQuery] GetSalesStatisticsQuery query, CancellationToken cancellationToken) =>
        QuerySender.Send(query, cancellationToken);
}
