using Comgas.Application.Business.Catalog.Management;
using Comgas.BuildingBlocks.Domain.Persistence;

namespace Comgas.Application.Business.Catalog;

/// <summary>Lecturas del catálogo público, sin seguimiento de cambios (PER-02). Solo lo activo.</summary>
public interface ICatalogReadRepository : IReadOnlyRepository
{
    Task<IReadOnlyList<ProductDto>> GetActiveProducts(CancellationToken cancellationToken);

    Task<ProductDto?> FindActiveProductBySlug(string slug, CancellationToken cancellationToken);

    /// <summary>También los que no se venden, para el panel.</summary>
    Task<IReadOnlyList<ManagedProductDto>> GetManagedProducts(CancellationToken cancellationToken);

    /// <summary>Los últimos cambios de precio y disponibilidad, del más reciente al más antiguo.</summary>
    Task<IReadOnlyList<ProductChangeDto>> GetProductChanges(int maxChanges, CancellationToken cancellationToken);

    /// <summary>También los cerrados, para el panel; con id, solo ese.</summary>
    Task<IReadOnlyList<ManagedPickupPointDto>> GetManagedPickupPoints(IReadOnlyCollection<Guid>? pickupPointIds, CancellationToken cancellationToken);

    /// <summary>Todos, con o sin servicio, para el panel; con id, solo ese.</summary>
    Task<IReadOnlyList<ManagedMunicipalityDto>> GetManagedMunicipalities(Guid? municipalityId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ProvinceDto>> GetProvinces(CancellationToken cancellationToken);

    Task<bool> ProvinceExists(Guid provinceId, CancellationToken cancellationToken);

    Task<IReadOnlyList<MunicipalityDto>> GetMunicipalities(Guid provinceId, CancellationToken cancellationToken);

    /// <summary>Municipio y provincia por id; null si el municipio no existe.</summary>
    Task<MunicipalityLocationDto?> FindMunicipalityLocation(Guid municipalityId, CancellationToken cancellationToken);

    /// <summary>Un punto, activo o no (el de un pedido ya hecho); null si no existe.</summary>
    Task<PickupPointDto?> FindPickupPoint(Guid pickupPointId, CancellationToken cancellationToken);

    /// <summary>Las fechas de vuelta de lo agotado anteriores a today no salen.</summary>
    Task<IReadOnlyList<PickupPointDto>> GetActivePickupPoints(Guid? provinceId, Guid? municipalityId, Guid? productId, DateOnly today, CancellationToken cancellationToken);
}
