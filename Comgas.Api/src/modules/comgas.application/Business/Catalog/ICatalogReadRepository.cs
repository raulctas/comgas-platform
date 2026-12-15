using Comgas.BuildingBlocks.Domain.Persistence;

namespace Comgas.Application.Business.Catalog;

/// <summary>Lecturas del catálogo público, sin seguimiento de cambios (PER-02). Solo lo activo.</summary>
public interface ICatalogReadRepository : IReadOnlyRepository
{
    Task<IReadOnlyList<ProductDto>> GetActiveProducts(CancellationToken cancellationToken);

    Task<ProductDto?> FindActiveProductBySlug(string slug, CancellationToken cancellationToken);

    Task<IReadOnlyList<ProvinceDto>> GetProvinces(CancellationToken cancellationToken);

    Task<bool> ProvinceExists(Guid provinceId, CancellationToken cancellationToken);

    Task<IReadOnlyList<MunicipalityDto>> GetMunicipalities(Guid provinceId, CancellationToken cancellationToken);

    Task<IReadOnlyList<PickupPointDto>> GetActivePickupPoints(Guid? provinceId, Guid? municipalityId, Guid? productId, CancellationToken cancellationToken);
}
