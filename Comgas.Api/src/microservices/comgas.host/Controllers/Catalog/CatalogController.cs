using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Catalog.Queries;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Comgas.Host.Controllers.Catalog;

/// <summary>Catálogo público: productos, provincias, municipios y puntos de entrega (HU-01, HU-02).</summary>
[AllowAnonymous]
public sealed class CatalogController(ICommandSender commandSender, IQuerySender querySender) : ComgasController(commandSender, querySender)
{
    [HttpGet("~/products")]
    public Task<IReadOnlyList<ProductDto>> GetProducts(CancellationToken cancellationToken) =>
        QuerySender.Send(new GetProductsQuery(), cancellationToken);

    [HttpGet("~/products/{slug:regex(^[[a-z0-9-]]{{3,60}}$)}")]
    public Task<ProductDto> GetProductBySlug(string slug, CancellationToken cancellationToken) =>
        QuerySender.Send(new GetProductBySlugQuery(slug), cancellationToken);

    [HttpGet("~/provinces")]
    public Task<IReadOnlyList<ProvinceDto>> GetProvinces(CancellationToken cancellationToken) =>
        QuerySender.Send(new GetProvincesQuery(), cancellationToken);

    [HttpGet("~/provinces/{provinceId:guid}/municipalities")]
    public Task<IReadOnlyList<MunicipalityDto>> GetMunicipalities(Guid provinceId, CancellationToken cancellationToken) =>
        QuerySender.Send(new GetMunicipalitiesByProvinceIdQuery(provinceId), cancellationToken);

    [HttpGet("~/pickup-points")]
    public Task<IReadOnlyList<PickupPointDto>> GetPickupPoints(Guid? provinceId, Guid? municipalityId, Guid? productId, CancellationToken cancellationToken) =>
        QuerySender.Send(new GetPickupPointsQuery(provinceId, municipalityId, productId), cancellationToken);
}
