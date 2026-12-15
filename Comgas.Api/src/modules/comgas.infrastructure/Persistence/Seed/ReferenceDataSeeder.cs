using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain.Common;
using Comgas.Domain.Locations;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;
using Comgas.Infrastructure.Persistence.Development;
using Microsoft.Extensions.Logging;

namespace Comgas.Infrastructure.Persistence.Seed;

/// <summary>
/// Datos de arranque de Seed/reference-data.json: productos y puntos de entrega con su horario (comgas.host seed
/// --reference-data, y en desarrollo al arrancar). Inserta lo que falta y nunca cambia lo que ya existe, porque el
/// administrador lo mantiene desde el panel. Al crear un punto activa su municipio.
/// </summary>
public sealed class ReferenceDataSeeder(
    IUnitOfWork unitOfWork,
    IProductRepository products,
    IMunicipalityRepository municipalities,
    IPickupPointRepository pickupPoints,
    ILogger<ReferenceDataSeeder> logger) : IDevelopmentData
{
    private static readonly Action<ILogger, string, string, Exception?> Inserted = LoggerMessage.Define<string, string>(
        LogLevel.Information, new EventId(1, nameof(Inserted)), "Reference data inserted: {Kind} {Key}");

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var data = Read();
        var productIds = new List<Guid>();
        foreach (var item in data.Products)
        {
            var product = await products.FindBySlug(item.Slug, cancellationToken);
            if (product is null)
            {
                product = Product.Create(item.Slug, item.Name, item.Type, item.WeightKilograms, Money.Dollars(item.Price), item.SortOrder);
                products.Insert(product);
                Inserted(logger, nameof(Product), item.Slug, null);
            }

            productIds.Add(product.Id);
        }

        var defaults = data.PickupPointDefaults;
        foreach (var (item, index) in data.PickupPoints.Select((item, index) => (item, index)))
        {
            if (await pickupPoints.FindByCode(item.Code, cancellationToken) is not null)
            {
                continue;
            }

            var municipality = await municipalities.FindByName(item.Province, item.Municipality, cancellationToken)
                ?? throw new InvalidOperationException($"Municipality {item.Municipality} ({item.Province}) does not exist.");
            municipality.Activate();
            var hours = item.Days.Select(day => new OpeningHours(day, Time(defaults.OpensAt), Time(defaults.ClosesAt))).ToList();
            var name = string.Create(CultureInfo.InvariantCulture, $"Punto de entrega de {item.Municipality}");
            pickupPoints.Insert(PickupPoint.Create(item.Code, municipality, new PickupPointData(name, defaults.Address, null, null, hours, productIds, index + 1, IsProvisional: true)));
            Inserted(logger, nameof(PickupPoint), item.Code, null);
        }

        await unitOfWork.CommitAsync(cancellationToken);
    }

    internal static ReferenceData Read()
    {
        using var stream = typeof(ReferenceDataSeeder).Assembly.GetManifestResourceStream("Seed.reference-data.json")!;
        return JsonSerializer.Deserialize<ReferenceData>(stream, JsonOptions)!;
    }

    private static TimeOnly Time(string value) => TimeOnly.ParseExact(value, "HH:mm", CultureInfo.InvariantCulture);
}

internal sealed record ReferenceData(
    IReadOnlyList<ReferenceProduct> Products,
    IReadOnlyList<ReferencePickupPoint> PickupPoints,
    ReferencePickupPointDefaults PickupPointDefaults);

internal sealed record ReferenceProduct(string Slug, string Name, ProductType Type, decimal? WeightKilograms, decimal Price, int SortOrder);

internal sealed record ReferencePickupPoint(string Code, string Province, string Municipality, IReadOnlyList<WeekDay> Days);

internal sealed record ReferencePickupPointDefaults(string OpensAt, string ClosesAt, string Address);
