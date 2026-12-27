using Comgas.Application.Business.Catalog.Management;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Comgas.BuildingBlocks.Host.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Comgas.Host.Controllers.Management;

/// <summary>Puntos de entrega en el panel: datos, horario, alta y cierre. Un gestor solo ve los suyos; los cambia un administrador.</summary>
[Authorize(Policy = AuthorizationPolicies.Management)]
public sealed class ManagedPickupPointsController(ICommandSender commandSender, IQuerySender querySender) : ComgasController(commandSender, querySender)
{
    [HttpGet("~/management/pickup-points")]
    public Task<IReadOnlyList<ManagedPickupPointDto>> GetAll(CancellationToken cancellationToken) =>
        QuerySender.Send(new GetManagedPickupPointsQuery(), cancellationToken);

    [HttpPost("~/management/pickup-points")]
    [Authorize(Policy = AuthorizationPolicies.Administration)]
    [ProducesResponseType<ManagedPickupPointDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreatePickupPointCommand command, CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created, await CommandSender.Send(command, cancellationToken));

    [HttpPut("~/management/pickup-points/{pickupPointId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.Administration)]
    public Task<ManagedPickupPointDto> Update(Guid pickupPointId, UpdatePickupPointCommand command, CancellationToken cancellationToken) =>
        CommandSender.Send(command with { PickupPointId = pickupPointId }, cancellationToken);
}
