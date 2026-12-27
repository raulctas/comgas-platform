using Comgas.Application.Business.Accounts.Management;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Comgas.BuildingBlocks.Host.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Comgas.Host.Controllers.Management;

/// <summary>Clientes en el panel: los ven gestores, administradores y la dirección; los gestionan solo los administradores.</summary>
[Authorize(Policy = AuthorizationPolicies.OrderReading)]
public sealed class CustomersController(ICommandSender commandSender, IQuerySender querySender) : ComgasController(commandSender, querySender)
{
    [HttpGet("~/management/customers")]
    public Task<PageDto<CustomerSummaryDto>> GetByFilters([FromQuery] GetCustomersQuery query, CancellationToken cancellationToken) =>
        QuerySender.Send(query, cancellationToken);

    /// <summary>Crea la cuenta y le envía la invitación (account.invite).</summary>
    [Authorize(Policy = AuthorizationPolicies.Administration)]
    [HttpPost("~/management/customers")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> Invite(InviteCustomerCommand command, CancellationToken cancellationToken)
    {
        var userId = await CommandSender.Send(command, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new { userId });
    }

    [Authorize(Policy = AuthorizationPolicies.Administration)]
    [HttpPut("~/management/customers/{customerId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> Update(Guid customerId, UpdateCustomerCommand command, CancellationToken cancellationToken) =>
        Do(command with { UserId = customerId }, cancellationToken);

    /// <summary>Bloquea o devuelve el acceso.</summary>
    [Authorize(Policy = AuthorizationPolicies.Administration)]
    [HttpPut("~/management/customers/{customerId:guid}/access")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> ChangeAccess(Guid customerId, ChangeAccountAccessCommand command, CancellationToken cancellationToken) =>
        Do(command with { UserId = customerId, IsStaff = false }, cancellationToken);

    [Authorize(Policy = AuthorizationPolicies.Administration)]
    [HttpPost("~/management/customers/{customerId:guid}/invitations")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> ResendInvitation(Guid customerId, CancellationToken cancellationToken) =>
        Do(new ResendInvitationCommand(customerId, IsStaff: false), cancellationToken);

    [Authorize(Policy = AuthorizationPolicies.Administration)]
    [HttpPost("~/management/customers/{customerId:guid}/email-confirmation")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> ConfirmEmail(Guid customerId, CancellationToken cancellationToken) =>
        Do(new ConfirmCustomerEmailCommand(customerId), cancellationToken);

    [Authorize(Policy = AuthorizationPolicies.Administration)]
    [HttpDelete("~/management/customers/{customerId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> Delete(Guid customerId, CancellationToken cancellationToken) =>
        Do(new DeleteCustomerCommand(customerId), cancellationToken);

    private async Task<IActionResult> Do(Command command, CancellationToken cancellationToken)
    {
        await CommandSender.Send(command, cancellationToken);
        return NoContent();
    }
}
