using Comgas.Application.Business.Catalog.Management;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Comgas.BuildingBlocks.Host.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Comgas.Host.Controllers.Management;

/// <summary>Productos en el panel: altas, textos, precio, si se venden, bajas y registro de cambios (solo administradores).</summary>
[Authorize(Policy = AuthorizationPolicies.Administration)]
public sealed class ManagedProductsController(ICommandSender commandSender, IQuerySender querySender) : ComgasController(commandSender, querySender)
{
    [HttpGet("~/management/products")]
    public Task<IReadOnlyList<ManagedProductDto>> GetAll(CancellationToken cancellationToken) =>
        QuerySender.Send(new GetManagedProductsQuery(), cancellationToken);

    [HttpGet("~/management/products/changes")]
    public Task<IReadOnlyList<ProductChangeDto>> GetChanges(CancellationToken cancellationToken) =>
        QuerySender.Send(new GetProductChangesQuery(), cancellationToken);

    [HttpPost("~/management/products")]
    [ProducesResponseType<ManagedProductDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ManagedProductDto>> Create(CreateProductCommand command, CancellationToken cancellationToken)
    {
        var product = await CommandSender.Send(command, cancellationToken);
        return Created(new Uri($"/management/products/{product.ProductId}", UriKind.Relative), product);
    }

    [HttpPut("~/management/products/{productId:guid}/texts")]
    public Task<ManagedProductDto> UpdateTexts(Guid productId, UpdateProductTextsCommand command, CancellationToken cancellationToken) =>
        CommandSender.Send(command with { ProductId = productId }, cancellationToken);

    [HttpDelete("~/management/products/{productId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid productId, CancellationToken cancellationToken)
    {
        await CommandSender.Send(new DeleteProductCommand(productId), cancellationToken);
        return NoContent();
    }

    [HttpPut("~/management/products/{productId:guid}")]
    public Task<ManagedProductDto> Update(Guid productId, UpdateProductCommand command, CancellationToken cancellationToken) =>
        CommandSender.Send(command with { ProductId = productId }, cancellationToken);
}
