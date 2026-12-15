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

using Comgas.Domain.Emails;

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
    Domain.Invoices.IInvoiceIssuerRepository invoiceIssuers,
    Domain.Users.IUserRepository users,
    IOutboxEmailRepository outboxEmails,
    Application.Business.Accounts.IAccountLinks accountLinks,
    BuildingBlocks.Domain.Time.IDateTimeProvider clock,
    Microsoft.Extensions.Options.IOptions<SeedOptions> seedOptions,
    ILogger<ReferenceDataSeeder> logger) : IDevelopmentData
{
    private static readonly Action<ILogger, string, string, Exception?> Inserted = LoggerMessage.Define<string, string>(
        LogLevel.Information, new EventId(1, nameof(Inserted)), "Reference data inserted: {Kind} {Key}");

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    /// <summary>En desarrollo: también los puntos de ejemplo (developmentOnly).</summary>
    public Task LoadAsync(CancellationToken cancellationToken) => LoadAsync(includeDevelopmentOnly: true, cancellationToken);

    public async Task LoadAsync(bool includeDevelopmentOnly, CancellationToken cancellationToken)
    {
        var data = Read();
        // Primer administrador (Seed:AdministratorEmail): se le invita como a cualquier gestor.
        if (seedOptions.Value.AdministratorEmail is { Length: > 0 } adminEmail && !await users.AnyAdministrator(cancellationToken))
        {
            var admin = Domain.Users.User.InviteStaff(adminEmail, seedOptions.Value.AdministratorName, Domain.Users.AccountRole.Administrator, "es");
            users.Insert(admin);
            Application.Business.Accounts.StaffInvitation.Queue(admin, outboxEmails, accountLinks, clock);
            Inserted(logger, "Administrator", adminEmail, null);
        }

        if (await invoiceIssuers.FindCurrent(cancellationToken) is null)
        {
            // Emisor provisional (Datos iniciales): sin RNC solo se factura en desarrollo y pruebas.
            invoiceIssuers.Insert(Domain.Invoices.InvoiceIssuer.Create(
                new Domain.Invoices.InvoiceIssuerData("ENERGY & COMGAS SRL", null, null, "COMGAS SURL", "Zona Franca, República Dominicana", "DO",
                    "facturacion@comgas.example", "+18090000000", "F", "NC", null),
                isProvisional: true));
            Inserted(logger, "InvoiceIssuer", "provisional", null);
        }

        var productIds = new Dictionary<string, Guid>(StringComparer.Ordinal);
        foreach (var item in data.Products)
        {
            var product = await products.FindBySlug(item.Slug, cancellationToken);
            if (product is null)
            {
                product = Product.Create(item.Slug, item.Name, item.Type, item.WeightKilograms, Money.Dollars(item.Price), item.SortOrder, item.ProductId);
                products.Insert(product);
                Inserted(logger, nameof(Product), item.Slug, null);
            }

            productIds[item.Slug] = product.Id;
        }

        var defaults = data.PickupPointDefaults;
        foreach (var (item, index) in data.PickupPoints.Select((item, index) => (item, index)))
        {
            if ((item.DevelopmentOnly && !includeDevelopmentOnly) || await pickupPoints.FindByCode(item.Code, cancellationToken) is not null)
            {
                continue;
            }

            var municipality = await municipalities.FindByName(item.Province, item.Municipality, cancellationToken)
                ?? throw new InvalidOperationException($"Municipality {item.Municipality} ({item.Province}) does not exist.");
            municipality.Activate();
            var hours = item.Days.Select(day => new OpeningHours(day, Time(defaults.OpensAt), Time(defaults.ClosesAt))).ToList();
            var offered = item.ProductSlugs?.Select(slug => productIds[slug]).ToList() ?? [.. productIds.Values];
            var pointData = new PickupPointData(
                item.Name ?? $"COMGAS {item.Municipality}",
                $"Dirección pendiente de confirmar, {item.Municipality}",
                null,
                null,
                hours,
                offered,
                index + 1,
                IsProvisional: true);
            pickupPoints.Insert(PickupPoint.Create(item.Code, municipality, pointData, item.PickupPointId));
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

internal sealed record ReferenceProduct(Guid ProductId, string Slug, string Name, ProductType Type, decimal? WeightKilograms, decimal Price, int SortOrder);

internal sealed record ReferencePickupPoint(
    Guid PickupPointId,
    string Code,
    string Province,
    string Municipality,
    IReadOnlyList<WeekDay> Days,
    string? Name = null,
    IReadOnlyList<string>? ProductSlugs = null,
    bool DevelopmentOnly = false);

internal sealed record ReferencePickupPointDefaults(string OpensAt, string ClosesAt);

/// <summary>Sección Seed: el primer administrador.</summary>
public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public string? AdministratorEmail { get; init; }

    public string AdministratorName { get; init; } = "Administrador";
}
