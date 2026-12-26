using Comgas.Application.Business.Accounts;
using Comgas.Application.Business.Accounts.Management;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Comgas.BuildingBlocks.Host.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Comgas.Host.Controllers.Management;

/// <summary>Gestores y administradores: listado, alta, cambios y baja (administración).</summary>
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

    [HttpPut("~/management/staff-members/{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> Update(Guid userId, UpdateStaffMemberCommand command, CancellationToken cancellationToken) =>
        Do(command with { UserId = userId }, cancellationToken);

    /// <summary>Quita el acceso y revoca sus sesiones, o se lo devuelve.</summary>
    [HttpPut("~/management/staff-members/{userId:guid}/access")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> ChangeAccess(Guid userId, ChangeAccountAccessCommand command, CancellationToken cancellationToken) =>
        Do(command with { UserId = userId, IsStaff = true }, cancellationToken);

    [HttpPost("~/management/staff-members/{userId:guid}/invitations")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> ResendInvitation(Guid userId, CancellationToken cancellationToken) =>
        Do(new ResendInvitationCommand(userId, IsStaff: true), cancellationToken);

    [HttpDelete("~/management/staff-members/{userId:guid}/two-factor")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> DisableTwoFactor(Guid userId, CancellationToken cancellationToken) =>
        Do(new DisableStaffTwoFactorCommand(userId), cancellationToken);

    [HttpDelete("~/management/staff-members/{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> Delete(Guid userId, CancellationToken cancellationToken) =>
        Do(new DeleteStaffMemberCommand(userId), cancellationToken);

    private async Task<IActionResult> Do(Command command, CancellationToken cancellationToken)
    {
        await CommandSender.Send(command, cancellationToken);
        return NoContent();
    }
}
