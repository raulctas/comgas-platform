using System.ComponentModel.DataAnnotations;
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

/// <summary>GET ~/pickup-points: puntos activos de una provincia o de un municipio, y si se pide, que ofrezcan un producto.</summary>
public sealed record GetPickupPointsQuery(Guid? ProvinceId, Guid? MunicipalityId, Guid? ProductId) : Query<IReadOnlyList<PickupPointDto>>, IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ProvinceId is null && MunicipalityId is null)
        {
            yield return new ValidationResult("Pick a province or a municipality.", [nameof(ProvinceId), nameof(MunicipalityId)]);
        }
    }
}
