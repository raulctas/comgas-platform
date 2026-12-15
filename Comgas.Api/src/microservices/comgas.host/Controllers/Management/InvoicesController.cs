using Comgas.Application.Business.Invoices.Commands;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Comgas.BuildingBlocks.Host.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Comgas.Host.Controllers.Management;

/// <summary>Emisor de facturas y reenvío de facturas electrónicas (panel de administración).</summary>
[Authorize(Policy = AuthorizationPolicies.Administration)]
public sealed class InvoicesController(ICommandSender commandSender, IQuerySender querySender) : ComgasController(commandSender, querySender)
{
    /// <summary>Datos fiscales de ENERGY &amp; COMGAS SRL para las facturas nuevas; las emitidas no cambian.</summary>
    [HttpPut("~/management/invoice-issuer")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateIssuer(UpdateInvoiceIssuerCommand command, CancellationToken cancellationToken)
    {
        await CommandSender.Send(command, cancellationToken);
        return NoContent();
    }

    /// <summary>Reenvía a la DGII una factura pendiente con error o rechazada; nunca cambia importes.</summary>
    [HttpPost("~/management/invoices/{invoiceId:guid}/electronic-retries")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RetryElectronic(Guid invoiceId, CancellationToken cancellationToken)
    {
        await CommandSender.Send(new RetryElectronicInvoiceCommand(invoiceId), cancellationToken);
        return NoContent();
    }
}
