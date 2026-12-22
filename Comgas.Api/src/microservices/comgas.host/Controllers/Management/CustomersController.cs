using Comgas.Application.Business.Accounts.Management;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Comgas.BuildingBlocks.Host.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Comgas.Host.Controllers.Management;

/// <summary>Clientes en el panel (gestores y administradores).</summary>
[Authorize(Policy = AuthorizationPolicies.Management)]
public sealed class CustomersController(ICommandSender commandSender, IQuerySender querySender) : ComgasController(commandSender, querySender)
{
    [HttpGet("~/management/customers")]
    public Task<CustomerSummaryPageDto> GetByFilters([FromQuery] GetCustomersQuery query, CancellationToken cancellationToken) =>
        QuerySender.Send(query, cancellationToken);
}
