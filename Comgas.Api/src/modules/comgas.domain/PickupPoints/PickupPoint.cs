using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain.Locations;

namespace Comgas.Domain.PickupPoints;

/// <summary>
/// Lugar de COMGAS SURL donde el titular recoge su pedido. El pagador lo elige al comprar; la web lo muestra con su
/// dirección, su horario y los productos que ofrece.
/// </summary>
public sealed class PickupPoint : AggregateRoot, IHasRowVersion
{
    public const int CodeMaxLength = 20;
    public const int NameMaxLength = 120;
    public const int AddressMaxLength = 255;
    public const int DirectionsMaxLength = 500;
    public const int PhoneMaxLength = 20;

    private readonly List<PickupPointOpeningHour> _openingHours = [];
    private readonly List<PickupPointProduct> _availableProducts = [];

    /// <summary>Para EF Core.</summary>
    private PickupPoint()
    {
        Code = string.Empty;
        Name = string.Empty;
        Address = string.Empty;
    }

    private PickupPoint(Guid id, string code, Guid municipalityId)
        : base(id)
    {
        Code = code;
        MunicipalityId = municipalityId;
        Name = string.Empty;
        Address = string.Empty;
        IsActive = true;
    }

    public string Code { get; private set; }

    public string Name { get; private set; }

    public Guid MunicipalityId { get; private set; }

    public string Address { get; private set; }

    /// <summary>Cómo llegar.</summary>
    public string? Directions { get; private set; }

    public string? Phone { get; private set; }

    public decimal? Latitude { get; private set; }

    public decimal? Longitude { get; private set; }

    public int SortOrder { get; private set; }

    public bool IsActive { get; private set; }

    /// <summary>Dirección, horario o teléfono pendientes de confirmar con el cliente: la web lo marca como provisional.</summary>
    public bool IsProvisional { get; private set; }

    public int RowVersion { get; private set; }

    public IReadOnlyList<PickupPointOpeningHour> OpeningHours => [.. _openingHours.Where(hours => !hours.Deleted).OrderBy(hours => hours.WeekDay)];

    public IReadOnlyList<Guid> AvailableProductIds => [.. _availableProducts.Where(product => !product.Deleted).Select(product => product.ProductId)];

    /// <summary>Código único (lo comprueba la base de datos); el municipio tiene que estar activo.</summary>
    public static PickupPoint Create(string code, Municipality municipality, PickupPointData data, Guid? id = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentNullException.ThrowIfNull(municipality);
        if (!municipality.IsActive)
        {
            throw new ComgasException(ComgasErrors.MunicipalityNotActive, $"The municipality {municipality.Name} has no service.");
        }

        var point = new PickupPoint(id ?? Guid.CreateVersion7(), code.Trim().ToUpperInvariant(), municipality.Id);
        point.Update(data);
        return point;
    }

    /// <summary>Cambia los datos, el horario y los productos. Los pedidos ya pagados conservan su punto.</summary>
    public void Update(PickupPointData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentException.ThrowIfNullOrWhiteSpace(data.Name);
        ArgumentException.ThrowIfNullOrWhiteSpace(data.Address);
        Name = data.Name.Trim();
        Address = data.Address.Trim();
        Directions = NullIfEmpty(data.Directions);
        Phone = NullIfEmpty(data.Phone);
        Latitude = data.Latitude;
        Longitude = data.Longitude;
        SortOrder = data.SortOrder;
        IsProvisional = data.IsProvisional;
        SetOpeningHours(data.OpeningHours);
        SetAvailableProducts(data.AvailableProductIds);
    }

    /// <summary>Al menos un día abierto; un horario por día; apertura antes del cierre.</summary>
    public void SetOpeningHours(IReadOnlyCollection<OpeningHours> hours)
    {
        ArgumentNullException.ThrowIfNull(hours);
        if (hours.Count == 0)
        {
            throw new ComgasException(ComgasErrors.InvalidOpeningHours, "A pickup point opens at least one day a week.");
        }

        if (hours.Any(day => day.OpensAt >= day.ClosesAt) || hours.DistinctBy(day => day.WeekDay).Count() != hours.Count)
        {
            throw new ComgasException(ComgasErrors.InvalidOpeningHours, "Each day has one opening time before its closing time.");
        }

        if (OpeningHours.Select(day => new OpeningHours(day.WeekDay, day.OpensAt, day.ClosesAt)).SequenceEqual(hours.OrderBy(day => day.WeekDay)))
        {
            return;
        }

        foreach (var current in _openingHours.Where(day => !day.Deleted))
        {
            current.Delete();
        }

        _openingHours.AddRange(hours.Select(day => new PickupPointOpeningHour(Id, day)));
    }

    public void SetAvailableProducts(IReadOnlyCollection<Guid> productIds)
    {
        ArgumentNullException.ThrowIfNull(productIds);
        var wanted = productIds.Distinct().ToList();
        foreach (var current in _availableProducts)
        {
            if (!current.Deleted && !wanted.Contains(current.ProductId))
            {
                current.Delete();
            }
        }

        var kept = AvailableProductIds;
        _availableProducts.AddRange(wanted.Where(productId => !kept.Contains(productId)).Select(productId => new PickupPointProduct(Id, productId)));
    }

    /// <summary>Un punto inactivo no se ofrece en compras nuevas; sus pedidos pendientes siguen.</summary>
    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    public bool OffersProduct(Guid productId) => IsActive && AvailableProductIds.Contains(productId);

    protected override IEnumerable<IEntity> GetChildEntities() => [.. _openingHours, .. _availableProducts];

    private static string? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <summary>Datos editables de un punto de entrega.</summary>
public sealed record PickupPointData(
    string Name,
    string Address,
    string? Directions,
    string? Phone,
    IReadOnlyCollection<OpeningHours> OpeningHours,
    IReadOnlyCollection<Guid> AvailableProductIds,
    int SortOrder,
    bool IsProvisional,
    decimal? Latitude = null,
    decimal? Longitude = null);
