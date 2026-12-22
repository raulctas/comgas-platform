using Comgas.Application.Business.Accounts;
using Comgas.Application.Business.Accounts.Management;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Comgas.BuildingBlocks.Host.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Comgas.Host.Controllers.Management;

/// <summary>Listado, alta y baja de gestores (administración).</summary>
[Authorize(Policy = AuthorizationPolicies.Administration)]
public sealed class StaffMembersController(ICommandSender commandSender, IQuerySender querySender) : ComgasController(commandSender, querySender)
{
    [HttpGet("~/management/staff-members")]
    public Task<IReadOnlyList<StaffMemberDto>> GetAll(CancellationToken cancellationToken) =>
        QuerySender.Send(new GetStaffMembersQuery(), cancellationToken);

    /// <summary>Crea el gestor y le envía la invitación (staff.invite).</summary>
    [HttpPost("~/management/staff-members")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> Invite(InviteStaffMemberCommand command, CancellationToken cancellationToken)
    {
        var userId = await CommandSender.Send(command, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new { userId });
    }

    /// <summary>Desactiva el acceso y revoca sus sesiones.</summary>
    [HttpDelete("~/management/staff-members/{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid userId, CancellationToken cancellationToken)
    {
        await CommandSender.Send(new DeactivateStaffMemberCommand(userId), cancellationToken);
        return NoContent();
    }
}
