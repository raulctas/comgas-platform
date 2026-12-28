using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Comgas.Application.Business.Catalog;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;
using Comgas.Domain.Sales;

namespace Comgas.Application.Business.Sales;

/// <summary>GET ~/management/sales-quotas: cada producto en venta de cada punto, también de los cerrados.</summary>
public sealed record GetSalesQuotasQuery : Query<IReadOnlyList<SalesQuotaDto>>;

/// <summary>GET ~/management/sales-quotas/changes: los últimos cambios hechos a mano, del más reciente al más antiguo.</summary>
public sealed record GetSalesQuotaChangesQuery : Query<IReadOnlyList<SalesQuotaChangeDto>>
{
    public const int MaxChanges = 50;
}

/// <summary>GET ~/management/sales: lo vendido en cada punto. Pagado y sin cancelar; los pedidos de prueba no cuentan.</summary>
public sealed record GetPickupPointSalesQuery : Query<IReadOnlyList<PickupPointSalesDto>>, IValidatableObject
{
    /// <summary>Solo lo pagado desde ese día de Cuba; sin él, desde el principio.</summary>
    public DateOnly? From { get; init; }

    /// <summary>Solo lo pagado hasta ese día, incluido; sin él, hasta ahora.</summary>
    public DateOnly? To { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) => BusinessDays.Validate(From, To);
}

/// <param name="AvailableQuantity">Lo que queda a la venta; null si nadie ha puesto el cupo: no se vende.</param>
/// <param name="AwaitingPaymentQuantity">Reservado por pedidos sin pagar: ya no está en AvailableQuantity.</param>
/// <param name="SoldQuantity">Pagado y sin cancelar.</param>
/// <param name="BackOnSaleOn">Agotado: el día que se prevé volver a venderlo; null si no se sabe o ya pasó.</param>
/// <param name="RowVersion">null si nadie ha puesto el cupo.</param>
public sealed record SalesQuotaDto(
    Guid PickupPointId,
    string PickupPointName,
    string ProvinceName,
    bool IsPickupPointActive,
    Guid ProductId,
    LocalizedTextDto ProductName,
    int? AvailableQuantity,
    int AwaitingPaymentQuantity,
    int SoldQuantity,
    DateOnly? BackOnSaleOn,
    int? RowVersion);

/// <summary>QuantityFrom: null la primera vez. AuthorName: null si no lo hizo una persona.</summary>
public sealed record SalesQuotaChangeDto(
    Guid SalesQuotaChangeId,
    string PickupPointName,
    LocalizedTextDto ProductName,
    DateTime ChangedAt,
    string? AuthorName,
    int? QuantityFrom,
    int QuantityTo,
    DateOnly? BackOnSaleOn);

public sealed record PickupPointSalesDto(
    Guid PickupPointId,
    string PickupPointName,
    string ProvinceName,
    int OrdersQuantity,
    MoneyDto Amount,
    IReadOnlyList<ProductSalesDto> Products);

public sealed record ProductSalesDto(Guid ProductId, LocalizedTextDto ProductName, int Quantity);

public interface ISalesReadRepository : IReadOnlyRepository
{
    /// <summary>Las fechas de vuelta anteriores a today no salen.</summary>
    Task<IReadOnlyList<SalesQuotaDto>> GetQuotas(DateOnly today, CancellationToken cancellationToken);

    Task<IReadOnlyList<SalesQuotaChangeDto>> GetQuotaChanges(int maxChanges, CancellationToken cancellationToken);

    /// <summary>Los puntos con ventas entre esas horas (UTC, la última sin incluir), de más a menos importe.</summary>
    Task<IReadOnlyList<PickupPointSalesDto>> GetPickupPointSales(DateTime since, DateTime until, CancellationToken cancellationToken);

    /// <summary>Lo vendido entre esas horas (UTC, la última sin incluir), en un punto o en todos.</summary>
    Task<HourlySales> GetHourlySales(DateTime since, DateTime until, Guid? pickupPointId, CancellationToken cancellationToken);
}

/// <summary>
/// PUT ~/management/sales-quotas/{pickupPointId}/{productId}: cuántas unidades quedan a la venta. RowVersion es la del
/// listado (null si no había cupo): si alguien lo cambió o compró después, 409 (ConcurrentUpdate).
/// </summary>
public sealed record SetSalesQuotaCommand : Command
{
    /// <summary>El de la ruta.</summary>
    [JsonIgnore]
    public Guid PickupPointId { get; init; }

    /// <summary>El de la ruta.</summary>
    [JsonIgnore]
    public Guid ProductId { get; init; }

    [Required]
    [Range(0, SalesQuota.MaxQuantity)]
    public int? AvailableQuantity { get; init; }

    /// <summary>Con 0 unidades, el día que se prevé volver a venderlo: de hoy a un año (InvalidBackOnSaleDate). Con unidades se borra.</summary>
    public DateOnly? BackOnSaleOn { get; init; }

    public int? RowVersion { get; init; }
}

public sealed class SetSalesQuotaCommandHandler(
    IUnitOfWork unitOfWork,
    ISalesQuotaRepository quotas,
    IPickupPointRepository pickupPoints,
    IProductRepository products,
    IDateTimeProvider clock) : CommandHandler<SetSalesQuotaCommand>(unitOfWork)
{
    public override async Task Handle(SetSalesQuotaCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.AvailableQuantity == 0 && command.BackOnSaleOn is { } date && (date < clock.Today || date > clock.Today.AddYears(1)))
        {
            throw new ComgasException(ComgasErrors.InvalidBackOnSaleDate, "The back on sale date must be within the next year.");
        }

        var point = await pickupPoints.GetById(command.PickupPointId, cancellationToken);
        var product = await products.GetById(command.ProductId, cancellationToken);
        if (!point.AvailableProductIds.Contains(product.Id))
        {
            throw new ComgasException(ComgasErrors.ProductNotAvailableAtPickupPoint, $"The pickup point does not offer {product.Slug}.");
        }

        var quota = await quotas.FindBy(point.Id, product.Id, cancellationToken);
        if (quota?.RowVersion != command.RowVersion)
        {
            throw new ConcurrentUpdateException(nameof(SalesQuota), $"{point.Code} {product.Slug}");
        }

        if (quota is null)
        {
            quotas.Insert(new SalesQuota(point.Id, product.Id, command.AvailableQuantity!.Value, command.BackOnSaleOn));
        }
        else
        {
            quota.ChangeTo(command.AvailableQuantity!.Value, command.BackOnSaleOn);
        }

        await UnitOfWork.CommitAsync(cancellationToken);
    }
}
