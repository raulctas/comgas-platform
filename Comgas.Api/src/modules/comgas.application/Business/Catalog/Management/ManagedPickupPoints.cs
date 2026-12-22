using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain.Locations;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;

namespace Comgas.Application.Business.Catalog.Management;

/// <summary>GET ~/management/pickup-points: todos los puntos, también los cerrados, por orden.</summary>
public sealed record GetManagedPickupPointsQuery : Query<IReadOnlyList<ManagedPickupPointDto>>;

/// <summary>GET ~/management/municipalities: los municipios con servicio, donde se puede abrir un punto.</summary>
public sealed record GetServedMunicipalitiesQuery : Query<IReadOnlyList<MunicipalityLocationDto>>;

/// <summary>AvailableProductIds incluye los productos que ahora no se venden. OpenOrdersQuantity: pedidos sin terminar.</summary>
public sealed record ManagedPickupPointDto(
    Guid PickupPointId,
    string Code,
    string Name,
    Guid MunicipalityId,
    string MunicipalityName,
    string ProvinceName,
    string Address,
    string? Directions,
    string? Phone,
    IReadOnlyList<OpeningHourDto> OpeningHours,
    IReadOnlyList<Guid> AvailableProductIds,
    bool IsProvisional,
    bool IsActive,
    int OpenOrdersQuantity,
    int RowVersion);

/// <summary>Lo que se escribe al crear un punto y al cambiarlo.</summary>
public abstract record PickupPointForm : Command<ManagedPickupPointDto>, IValidatableObject
{
    private const string TimeFormat = "HH:mm";

    [Required]
    [StringLength(PickupPoint.NameMaxLength, MinimumLength = 2)]
    public string? Name { get; init; }

    [Required]
    [StringLength(250, MinimumLength = 5)]
    public string? Address { get; init; }

    /// <summary>Cómo llegar.</summary>
    [StringLength(PickupPoint.DirectionsMaxLength)]
    public string? Directions { get; init; }

    [StringLength(PickupPoint.PhoneMaxLength)]
    [RegularExpression(@"^\+?[\d\s()-]{6,}$")]
    public string? Phone { get; init; }

    /// <summary>Hora de Cuba; un día que no está es un día cerrado.</summary>
    [Required]
    [MinLength(1)]
    [MaxLength(7)]
    public IReadOnlyList<OpeningHourDto>? OpeningHours { get; init; }

    [Required]
    [MinLength(1)]
    [MaxLength(50)]
    public IReadOnlyList<Guid>? AvailableProductIds { get; init; }

    [Required]
    public bool? IsProvisional { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (OpeningHours!.Any(day => !IsTime(day.OpensAt) || !IsTime(day.ClosesAt)))
        {
            yield return new ValidationResult("Times are HH:mm.", [nameof(OpeningHours)]);
        }
    }

    internal PickupPointData ToData(int sortOrder, decimal? latitude, decimal? longitude) => new(
        Name!,
        Address!,
        Directions,
        Phone,
        [.. OpeningHours!.Select(day => new OpeningHours(day.WeekDay, Time(day.OpensAt), Time(day.ClosesAt)))],
        AvailableProductIds!,
        sortOrder,
        IsProvisional!.Value,
        latitude,
        longitude);

    private static bool IsTime(string value) => TimeOnly.TryParseExact(value, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    private static TimeOnly Time(string value) => TimeOnly.ParseExact(value, TimeFormat, CultureInfo.InvariantCulture);
}

/// <summary>POST ~/management/pickup-points: un punto nuevo, abierto, en un municipio con servicio.</summary>
public sealed record CreatePickupPointCommand : PickupPointForm
{
    [Required]
    public Guid? MunicipalityId { get; init; }
}

/// <summary>
/// PUT ~/management/pickup-points/{pickupPointId}. No cambia de municipio. Cerrado (IsActive: false) no se ofrece en
/// compras nuevas y sus pedidos siguen. RowVersion es la del listado: si alguien lo cambió después, 409.
/// </summary>
public sealed record UpdatePickupPointCommand : PickupPointForm
{
    /// <summary>El de la ruta.</summary>
    [JsonIgnore]
    public Guid PickupPointId { get; init; }

    [Required]
    public bool? IsActive { get; init; }

    [Required]
    public int? RowVersion { get; init; }
}

public sealed class GetManagedPickupPointsQueryHandler(ICatalogReadRepository catalog)
    : QueryHandler<GetManagedPickupPointsQuery, IReadOnlyList<ManagedPickupPointDto>>
{
    public override Task<IReadOnlyList<ManagedPickupPointDto>> Handle(GetManagedPickupPointsQuery query, CancellationToken cancellationToken) =>
        catalog.GetManagedPickupPoints(null, cancellationToken);
}

public sealed class GetServedMunicipalitiesQueryHandler(ICatalogReadRepository catalog)
    : QueryHandler<GetServedMunicipalitiesQuery, IReadOnlyList<MunicipalityLocationDto>>
{
    public override Task<IReadOnlyList<MunicipalityLocationDto>> Handle(GetServedMunicipalitiesQuery query, CancellationToken cancellationToken) =>
        catalog.GetServedMunicipalities(cancellationToken);
}

public sealed class CreatePickupPointCommandHandler(
    IUnitOfWork unitOfWork,
    IPickupPointRepository points,
    IMunicipalityRepository municipalities,
    IProductRepository products,
    ICatalogReadRepository catalog) : CommandHandler<CreatePickupPointCommand, ManagedPickupPointDto>(unitOfWork)
{
    public override async Task<ManagedPickupPointDto> Handle(CreatePickupPointCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var municipality = await municipalities.GetById(command.MunicipalityId!.Value, cancellationToken);
        await products.CheckExist(command.AvailableProductIds!, cancellationToken);
        var location = await catalog.FindMunicipalityLocation(municipality.Id, cancellationToken);
        var data = command.ToData(await points.NextSortOrder(cancellationToken), null, null);
        var point = PickupPoint.Create(await FreeCode(location!, cancellationToken), municipality, data);
        points.Insert(point);
        await UnitOfWork.CommitAsync(cancellationToken);
        return (await catalog.GetManagedPickupPoints(point.Id, cancellationToken))[0];
    }

    /// <summary>Provincia y municipio en tres letras (CIE-CRU); si ya existe, con un número (CIE-CRU-2).</summary>
    private async Task<string> FreeCode(MunicipalityLocationDto location, CancellationToken cancellationToken)
    {
        var prefix = $"{Letters(location.ProvinceName)}-{Letters(location.MunicipalityName)}";
        var code = prefix;
        for (var number = 2; await points.FindByCode(code, cancellationToken) is not null; number++)
        {
            code = $"{prefix}-{number}";
        }

        return code;
    }

    private static string Letters(string name) =>
        string.Concat(name.Normalize(NormalizationForm.FormD).Where(char.IsAsciiLetter).Take(3)).ToUpperInvariant();
}

public sealed class UpdatePickupPointCommandHandler(
    IUnitOfWork unitOfWork,
    IPickupPointRepository points,
    IProductRepository products,
    ICatalogReadRepository catalog) : CommandHandler<UpdatePickupPointCommand, ManagedPickupPointDto>(unitOfWork)
{
    public override async Task<ManagedPickupPointDto> Handle(UpdatePickupPointCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var point = await points.GetById(command.PickupPointId, cancellationToken);
        if (point.RowVersion != command.RowVersion)
        {
            throw new ConcurrentUpdateException(nameof(PickupPoint), point.Code);
        }

        await products.CheckExist(command.AvailableProductIds!, cancellationToken);
        point.Update(command.ToData(point.SortOrder, point.Latitude, point.Longitude));
        if (command.IsActive!.Value)
        {
            point.Activate();
        }
        else
        {
            point.Deactivate();
        }

        points.MarkChanged(point);
        await UnitOfWork.CommitAsync(cancellationToken);
        return (await catalog.GetManagedPickupPoints(point.Id, cancellationToken))[0];
    }
}

internal static class ProductRepositoryExtensions
{
    public static async Task CheckExist(this IProductRepository products, IReadOnlyList<Guid> productIds, CancellationToken cancellationToken)
    {
        var found = (await products.GetByIds([.. productIds], cancellationToken)).Select(product => product.Id);
        if (productIds.Except(found).ToList() is [var missing, ..])
        {
            throw new NotFoundException(nameof(Product), missing);
        }
    }
}
