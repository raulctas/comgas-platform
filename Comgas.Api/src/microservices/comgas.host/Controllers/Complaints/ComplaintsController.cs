using Comgas.Application.Business.Complaints;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Comgas.BuildingBlocks.Host.RateLimiting;
using Comgas.BuildingBlocks.Host.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Comgas.Host.Controllers.Complaints;

/// <summary>Consultas, quejas y sugerencias: las envía cualquiera; las ven la dirección y los administradores.</summary>
[Authorize(Policy = AuthorizationPolicies.Direction)]
public sealed class ComplaintsController(ICommandSender commandSender, IQuerySender querySender) : ComgasController(commandSender, querySender)
{
    [HttpPost("~/complaints")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.PublicMessages)]
    [ProducesResponseType<TrackingCodeDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Submit(SubmitComplaintCommand command, CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created, await CommandSender.Send(command, cancellationToken));

    [HttpGet("~/management/complaints")]
    public Task<PageDto<ComplaintDto>> GetAll([FromQuery] GetComplaintsQuery query, CancellationToken cancellationToken) =>
        QuerySender.Send(query, cancellationToken);

    [HttpGet("~/management/complaints/statistics")]
    public Task<IReadOnlyList<PickupPointComplaintsDto>> GetStatistics([FromQuery] GetComplaintStatisticsQuery query, CancellationToken cancellationToken) =>
        QuerySender.Send(query, cancellationToken);

    [HttpPut("~/management/complaints/{complaintId:guid}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetStatus(Guid complaintId, SetComplaintStatusCommand command, CancellationToken cancellationToken)
    {
        await CommandSender.Send(command with { ComplaintId = complaintId }, cancellationToken);
        return NoContent();
    }
}
