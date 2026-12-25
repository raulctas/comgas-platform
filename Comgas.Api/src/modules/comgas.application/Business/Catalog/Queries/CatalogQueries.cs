using Comgas.BuildingBlocks.Application.Messaging;

namespace Comgas.Application.Business.Catalog.Queries;

/// <summary>GET ~/products: productos activos por orden.</summary>
public sealed record GetProductsQuery : Query<IReadOnlyList<ProductDto>>;

/// <summary>GET ~/products/{slug}.</summary>
public sealed record GetProductBySlugQuery(string Slug) : Query<ProductDto>;

/// <summary>GET ~/provinces.</summary>
public sealed record GetProvincesQuery : Query<IReadOnlyList<ProvinceDto>>;

/// <summary>GET ~/provinces/{provinceId}/municipalities.</summary>
public sealed record GetMunicipalitiesByProvinceIdQuery(Guid ProvinceId) : Query<IReadOnlyList<MunicipalityDto>>;

/// <summary>GET ~/pickup-points: puntos activos; si se pide, solo los de una provincia o un municipio, o los que ofrecen un producto.</summary>
public sealed record GetPickupPointsQuery(Guid? ProvinceId, Guid? MunicipalityId, Guid? ProductId) : Query<IReadOnlyList<PickupPointDto>>;
