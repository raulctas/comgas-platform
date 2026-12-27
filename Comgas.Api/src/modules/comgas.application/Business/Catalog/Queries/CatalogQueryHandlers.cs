using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Time;

namespace Comgas.Application.Business.Catalog.Queries;

public sealed class GetProductsQueryHandler(ICatalogReadRepository catalog) : QueryHandler<GetProductsQuery, IReadOnlyList<ProductDto>>
{
    public override Task<IReadOnlyList<ProductDto>> Handle(GetProductsQuery query, CancellationToken cancellationToken) =>
        catalog.GetActiveProducts(cancellationToken);
}

public sealed class GetProductBySlugQueryHandler(ICatalogReadRepository catalog) : QueryHandler<GetProductBySlugQuery, ProductDto>
{
    public override async Task<ProductDto> Handle(GetProductBySlugQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return await catalog.FindActiveProductBySlug(query.Slug, cancellationToken) ?? throw new NotFoundException("Product", query.Slug);
    }
}

public sealed class GetProvincesQueryHandler(ICatalogReadRepository catalog) : QueryHandler<GetProvincesQuery, IReadOnlyList<ProvinceDto>>
{
    public override Task<IReadOnlyList<ProvinceDto>> Handle(GetProvincesQuery query, CancellationToken cancellationToken) =>
        catalog.GetProvinces(cancellationToken);
}

public sealed class GetMunicipalitiesByProvinceIdQueryHandler(ICatalogReadRepository catalog)
    : QueryHandler<GetMunicipalitiesByProvinceIdQuery, IReadOnlyList<MunicipalityDto>>
{
    public override async Task<IReadOnlyList<MunicipalityDto>> Handle(GetMunicipalitiesByProvinceIdQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!await catalog.ProvinceExists(query.ProvinceId, cancellationToken))
        {
            throw new NotFoundException("Province", query.ProvinceId);
        }

        return await catalog.GetMunicipalities(query.ProvinceId, cancellationToken);
    }
}

public sealed class GetPickupPointsQueryHandler(ICatalogReadRepository catalog, IDateTimeProvider clock) : QueryHandler<GetPickupPointsQuery, IReadOnlyList<PickupPointDto>>
{
    public override Task<IReadOnlyList<PickupPointDto>> Handle(GetPickupPointsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return catalog.GetActivePickupPoints(query.ProvinceId, query.MunicipalityId, query.ProductId, clock.Today, cancellationToken);
    }
}
