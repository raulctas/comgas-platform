using Comgas.Application.Business.Contacts;
using Comgas.Application.Business.Contracts;
using Comgas.Application.Business.Contracts.Queries;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Comgas.Host.Controllers.Accounts;

/// <summary>Lo que el cliente necesita para comprar: qué puede llevarse y quién lo recoge en Cuba.</summary>
[Authorize(Roles = "Customer")]
public sealed class ContactsController(ICommandSender commandSender, IQuerySender querySender) : ComgasController(commandSender, querySender)
{
    /// <summary>También sin sesión: así se puede empezar a comprar antes de crear la cuenta. isBusiness solo cuenta antes de la primera compra.</summary>
    [AllowAnonymous]
    [HttpGet("~/purchase-options")]
    public Task<PurchaseOptionsDto> GetPurchaseOptions([FromQuery] bool isBusiness, CancellationToken cancellationToken) =>
        QuerySender.Send(new GetPurchaseOptionsQuery(isBusiness), cancellationToken);

    [HttpGet("~/accounts/me/contacts")]
    public Task<IReadOnlyList<ContactDto>> GetAll(CancellationToken cancellationToken) =>
        QuerySender.Send(new GetContactsQuery(), cancellationToken);

    [HttpPost("~/accounts/me/contacts")]
    [ProducesResponseType<ContactDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateContactCommand command, CancellationToken cancellationToken) =>
        Created("/accounts/me/contacts", await CommandSender.Send(command, cancellationToken));

    [HttpPut("~/accounts/me/contacts/{contactId:guid}")]
    public Task<ContactDto> Update(Guid contactId, UpdateContactCommand command, CancellationToken cancellationToken) =>
        CommandSender.Send(command with { ContactId = contactId }, cancellationToken);

    [HttpDelete("~/accounts/me/contacts/{contactId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid contactId, CancellationToken cancellationToken)
    {
        await CommandSender.Send(new DeleteContactCommand(contactId), cancellationToken);
        return NoContent();
    }
}
