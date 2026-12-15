using Comgas.Application.Business.Emails.Commands.RetryOutboxEmail;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Comgas.BuildingBlocks.Host.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Comgas.Host.Controllers.Management;

/// <summary>Cola de correos (panel de administración).</summary>
public sealed class OutboxEmailsController(ICommandSender commandSender, IQuerySender querySender) : ComgasController(commandSender, querySender)
{
    /// <summary>Vuelve a poner en cola un correo fallido, con los intentos a cero.</summary>
    [HttpPost("~/management/outbox-emails/{outboxEmailId:guid}/retries")]
    [Authorize(Policy = AuthorizationPolicies.Administration)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Retry(Guid outboxEmailId, CancellationToken cancellationToken)
    {
        await CommandSender.Send(new RetryOutboxEmailCommand(outboxEmailId), cancellationToken);
        return NoContent();
    }
}
