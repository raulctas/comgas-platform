using Comgas.Application.Business.Catalog.Management;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Comgas.BuildingBlocks.Host.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Comgas.Host.Controllers.Management;

/// <summary>Productos en el panel: precio, si se venden y registro de cambios (solo administradores).</summary>
[Authorize(Policy = AuthorizationPolicies.Administration)]
public sealed class ManagedProductsController(ICommandSender commandSender, IQuerySender querySender) : ComgasController(commandSender, querySender)
{
    [HttpGet("~/management/products")]
    public Task<IReadOnlyList<ManagedProductDto>> GetAll(CancellationToken cancellationToken) =>
        QuerySender.Send(new GetManagedProductsQuery(), cancellationToken);

    [HttpGet("~/management/products/changes")]
    public Task<IReadOnlyList<ProductChangeDto>> GetChanges(CancellationToken cancellationToken) =>
        QuerySender.Send(new GetProductChangesQuery(), cancellationToken);

    [HttpPut("~/management/products/{productId:guid}")]
    public Task<ManagedProductDto> Update(Guid productId, UpdateProductCommand command, CancellationToken cancellationToken) =>
        CommandSender.Send(command with { ProductId = productId }, cancellationToken);
}
