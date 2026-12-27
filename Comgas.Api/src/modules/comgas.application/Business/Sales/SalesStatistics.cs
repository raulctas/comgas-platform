using System.ComponentModel.DataAnnotations;
using Comgas.Application.Business.Catalog;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Common;

namespace Comgas.Application.Business.Sales;

/// <summary>Semanas de lunes a domingo o meses naturales, en la hora de Cuba.</summary>
public enum SalesPeriodUnit
{
    Week,
    Month,
}

/// <summary>
/// GET ~/management/sales/statistics: la evolución de las ventas en las últimas semanas o meses. El último es el actual,
/// que está a medias. Pagado y sin cancelar; los pedidos de prueba no cuentan.
/// </summary>
public sealed record GetSalesStatisticsQuery : Query<SalesStatisticsDto>
{
    public const int MaxPeriods = 12;

    [EnumDataType(typeof(SalesPeriodUnit))]
    public SalesPeriodUnit Unit { get; init; }

    [Range(1, MaxPeriods)]
    public int Periods { get; init; } = MaxPeriods;

    /// <summary>Sin él, todos los puntos.</summary>
    public Guid? PickupPointId { get; init; }
}

public sealed record SalesFiguresDto(int OrdersQuantity, int UnitsQuantity, MoneyDto Amount);

public sealed record SalesPeriodDto(DateOnly StartsOn, SalesFiguresDto Figures);

public sealed record ProductSalesTrendDto(Guid ProductId, LocalizedTextDto ProductName, int Quantity, int PreviousQuantity);

/// <param name="Periods">Del más antiguo al actual; también los que no tienen ventas.</param>
/// <param name="Previous">Las mismas semanas o meses justo antes, hasta el mismo momento: el actual está a medias.</param>
/// <param name="Products">Los vendidos ahora o antes, de más a menos unidades.</param>
public sealed record SalesStatisticsDto(
    IReadOnlyList<SalesPeriodDto> Periods,
    SalesFiguresDto Total,
    SalesFiguresDto Previous,
    IReadOnlyList<ProductSalesTrendDto> Products);

/// <summary>Los pedidos pagados en una hora (UTC).</summary>
public sealed record HourlyOrders(DateTime Hour, int OrdersQuantity, decimal Amount);

/// <summary>Las unidades de un producto pagadas en una hora (UTC).</summary>
public sealed record HourlyUnits(DateTime Hour, Guid ProductId, int Quantity);

/// <summary>Lo vendido por horas: se agrupa después en días de Cuba.</summary>
public sealed record HourlySales(IReadOnlyList<HourlyOrders> Orders, IReadOnlyList<HourlyUnits> Units, IReadOnlyDictionary<Guid, LocalizedTextDto> ProductNames);

public sealed class GetSalesStatisticsQueryHandler(ISalesReadRepository sales, IDateTimeProvider clock) : QueryHandler<GetSalesStatisticsQuery, SalesStatisticsDto>
{
    public override async Task<SalesStatisticsDto> Handle(GetSalesStatisticsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var now = clock.ToBusinessTime(clock.UtcNow);
        var today = now.Date;
        DateTime Shift(DateTime date, int periods) => query.Unit == SalesPeriodUnit.Week ? date.AddDays(7 * periods) : date.AddMonths(periods);
        var current = query.Unit == SalesPeriodUnit.Week ? today.AddDays(-(((int)today.DayOfWeek + 6) % 7)) : today.AddDays(1 - today.Day);
        var starts = Enumerable.Range(1 - query.Periods, query.Periods).Select(periods => Shift(current, periods)).ToList();
        var previousStart = Shift(starts[0], -query.Periods);
        var previousEnd = Shift(now, -query.Periods);

        // Un día de margen: el inicio es en la hora de Cuba, y aquí se pide en UTC.
        var hourly = await sales.GetHourlySales(previousStart.AddDays(-1), query.PickupPointId, cancellationToken);
        var orders = hourly.Orders.ToLookup(item => PeriodOf(item.Hour));
        var units = hourly.Units.ToLookup(item => PeriodOf(item.Hour));
        var isCurrent = starts.Select(start => (DateTime?)start).ToHashSet();

        // El inicio de su periodo; previousStart si es de antes, y null si no cuenta.
        DateTime? PeriodOf(DateTime hour)
        {
            var local = clock.ToBusinessTime(hour);
            return local >= starts[0] ? starts.FindLast(start => start <= local)
                : local >= previousStart && local < previousEnd ? previousStart
                : null;
        }

        SalesFiguresDto Figures(IEnumerable<DateTime?> periods)
        {
            var keys = periods.ToList();
            var paid = keys.SelectMany(key => orders[key]).ToList();
            return new SalesFiguresDto(
                paid.Sum(item => item.OrdersQuantity),
                keys.SelectMany(key => units[key]).Sum(item => item.Quantity),
                new MoneyDto(paid.Sum(item => item.Amount), Money.Dollars(0).CurrencyId));
        }

        var products = units.Where(group => group.Key is not null)
            .SelectMany(group => group, (group, item) => (IsCurrent: isCurrent.Contains(group.Key), item.ProductId, item.Quantity))
            .GroupBy(item => item.ProductId)
            .Select(group => new ProductSalesTrendDto(
                group.Key,
                hourly.ProductNames[group.Key],
                group.Where(item => item.IsCurrent).Sum(item => item.Quantity),
                group.Where(item => !item.IsCurrent).Sum(item => item.Quantity)))
            .OrderByDescending(product => product.Quantity).ThenBy(product => product.ProductName.Es, StringComparer.Ordinal);
        return new SalesStatisticsDto(
            [.. starts.Select(start => new SalesPeriodDto(DateOnly.FromDateTime(start), Figures([start])))],
            Figures(isCurrent),
            Figures([previousStart]),
            [.. products]);
    }
}
