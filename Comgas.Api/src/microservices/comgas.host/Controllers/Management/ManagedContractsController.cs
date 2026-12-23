using Comgas.Application.Business.Contracts.Management;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Comgas.BuildingBlocks.Host.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Comgas.Host.Controllers.Management;

/// <summary>Contratos en el panel: ficha, corrección de datos, suspender y reactivar (gestores y administradores).</summary>
[Authorize(Policy = AuthorizationPolicies.Management)]
public sealed class ManagedContractsController(ICommandSender commandSender, IQuerySender querySender) : ComgasController(commandSender, querySender)
{
    [HttpGet("~/management/contracts/{contractNumber}")]
    public Task<ManagedContractDto> GetByNumber(string contractNumber, CancellationToken cancellationToken) =>
        QuerySender.Send(new GetManagedContractQuery(contractNumber), cancellationToken);

    [HttpPut("~/management/contracts/{contractNumber}")]
    public Task<ManagedContractDto> Update(string contractNumber, UpdateContractCommand command, CancellationToken cancellationToken) =>
        CommandSender.Send(command with { ContractNumber = contractNumber }, cancellationToken);

    [HttpPost("~/management/contracts/{contractNumber}/status-changes")]
    public Task<ManagedContractDto> ChangeStatus(string contractNumber, ChangeContractStatusCommand command, CancellationToken cancellationToken) =>
        CommandSender.Send(command with { ContractNumber = contractNumber }, cancellationToken);
}
