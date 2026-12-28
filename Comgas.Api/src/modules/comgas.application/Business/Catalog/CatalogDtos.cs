using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;

namespace Comgas.Application.Business.Catalog;

public sealed record MoneyDto(decimal Amount, string CurrencyId);

/// <summary>Un texto en los dos idiomas de la web.</summary>
public sealed record LocalizedTextDto(string Es, string En);

public sealed record ProductDto(Guid ProductId, string Slug, LocalizedTextDto Name, LocalizedTextDto Description, ProductType Type, decimal? WeightKilograms, MoneyDto Price);

public sealed record ProvinceDto(Guid ProvinceId, string Name, bool HasCoverage);

/// <summary>HasCoverage: el municipio está activo y tiene al menos un punto de entrega activo.</summary>
public sealed record MunicipalityDto(Guid MunicipalityId, string Name, bool HasCoverage, int PickupPointsQuantity);

/// <summary>Horas en hora de Cuba, HH:mm.</summary>
public sealed record OpeningHourDto(WeekDay WeekDay, string OpensAt, string ClosesAt);

/// <summary>Un producto agotado en un punto y el día que se prevé volver a venderlo allí.</summary>
public sealed record ProductBackOnSaleDto(Guid ProductId, DateOnly BackOnSaleOn);

/// <summary>Las últimas unidades de un producto en un punto: menos de las que caben en un pedido.</summary>
public sealed record ProductLastItemsDto(Guid ProductId, int ItemsQuantity);

/// <param name="SoldOutProductIds">De los que ofrece, los que ahora no se pueden comprar: su cupo se ha acabado o nadie lo ha puesto.</param>
/// <param name="LastItems">De los que se pueden comprar, los que tienen menos unidades de las que caben en un pedido. De los demás no se dice cuántas quedan.</param>
/// <param name="BackOnSaleDates">De los agotados, los que tienen fecha de vuelta y no ha pasado.</param>
public sealed record PickupPointDto(
    Guid PickupPointId,
    string Code,
    string Name,
    bool IsProvisional,
    string MunicipalityName,
    string ProvinceName,
    string Address,
    string? Directions,
    string? Phone,
    IReadOnlyList<OpeningHourDto> OpeningHours,
    IReadOnlyList<Guid> AvailableProductIds,
    IReadOnlyList<Guid> SoldOutProductIds,
    IReadOnlyList<ProductLastItemsDto> LastItems,
    IReadOnlyList<ProductBackOnSaleDto> BackOnSaleDates,
    decimal? Latitude,
    decimal? Longitude);

public sealed record MunicipalityLocationDto(Guid MunicipalityId, string MunicipalityName, Guid ProvinceId, string ProvinceName);
