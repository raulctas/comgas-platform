using Comgas.Application.Business.Contracts;
using Comgas.Application.Business.Contracts.Commands.CreateContract;
using Comgas.Application.Business.Contracts.Queries;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Comgas.BuildingBlocks.Host.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Comgas.Host.Controllers.Contracts;

/// <summary>Alta de contratos y comprobación antes de comprar (HU-03, HU-04, HU-05). Sin sesión.</summary>
[AllowAnonymous]
public sealed class ContractsController(ICommandSender commandSender, IQuerySender querySender) : ComgasController(commandSender, querySender)
{
    [HttpPost("~/contracts")]
    [EnableRateLimiting(RateLimitPolicies.PublicForms)]
    [ProducesResponseType<ContractCreatedDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateContractCommand command, CancellationToken cancellationToken)
    {
        var created = await CommandSender.Send(command, cancellationToken);
        return Created(new Uri($"/contracts/{created.ContractNumber}/purchase-options", UriKind.Relative), created);
    }

    [HttpGet("~/contracts/{contractNumber}/purchase-options")]
    [EnableRateLimiting(RateLimitPolicies.PublicForms)]
    public Task<ContractPurchaseOptionsDto> GetPurchaseOptions(string contractNumber, CancellationToken cancellationToken) =>
        QuerySender.Send(new GetContractPurchaseOptionsQuery(contractNumber), cancellationToken);
}
