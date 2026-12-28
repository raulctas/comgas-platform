using System.ComponentModel.DataAnnotations;
using Comgas.Application.Business.Catalog;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Common;

namespace Comgas.Application.Business.Sales;

/// <summary>Cómo se reparte la evolución: por días, por semanas de lunes a domingo o por meses naturales, en la hora de Cuba.</summary>
public enum SalesPeriodUnit
{
    Day,
    Week,
    Month,
}

public static class SalesPeriods
{
    private const int MaxDays = 31;
    private const int MaxDaysInWeeks = 26 * 7;

    /// <summary>Por días hasta un mes, por semanas hasta medio año y por meses a partir de ahí.</summary>
    public static SalesPeriodUnit UnitFor(int days) => days switch
    {
        <= MaxDays => SalesPeriodUnit.Day,
        <= MaxDaysInWeeks => SalesPeriodUnit.Week,
        _ => SalesPeriodUnit.Month,
    };

    /// <summary>Ese día, el lunes de esa semana o el día 1 de ese mes.</summary>
    public static DateOnly StartOf(this SalesPeriodUnit unit, DateOnly day) => unit switch
    {
        SalesPeriodUnit.Day => day,
        SalesPeriodUnit.Week => day.AddDays(-(((int)day.DayOfWeek + 6) % 7)),
        _ => day.AddDays(1 - day.Day),
    };

    /// <summary>El día en que empieza cada periodo; el primero, en from aunque sea a mitad de semana o de mes.</summary>
    public static IReadOnlyList<DateOnly> StartsBetween(this SalesPeriodUnit unit, DateOnly from, DateOnly to) =>
        [.. Enumerable.Range(0, to.DayNumber - from.DayNumber + 1).Select(from.AddDays).Where(day => day == from || unit.StartOf(day) == day)];
}

/// <summary>
/// GET ~/management/sales/statistics: la evolución de las ventas entre dos días de Cuba, los dos incluidos. Pagado y sin
/// cancelar; los pedidos de prueba no cuentan.
/// </summary>
public sealed record GetSalesStatisticsQuery : Query<SalesStatisticsDto>, IValidatableObject
{
    [Required]
    public DateOnly? From { get; init; }

    [Required]
    public DateOnly? To { get; init; }

    /// <summary>Sin él, todos los puntos.</summary>
    public Guid? PickupPointId { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) => BusinessDays.Validate(From, To);
}

public sealed record SalesFiguresDto(int OrdersQuantity, int UnitsQuantity, MoneyDto Amount);

public sealed record SalesPeriodDto(DateOnly StartsOn, SalesFiguresDto Figures);

public sealed record ProductSalesTrendDto(Guid ProductId, LocalizedTextDto ProductName, int Quantity, int PreviousQuantity);

/// <param name="Unit">Días, semanas o meses, según lo largo que sea el periodo.</param>
/// <param name="Periods">Del más antiguo al más reciente; también los que no tienen ventas.</param>
/// <param name="Previous">Los mismos días justo antes; si el último es hoy, hasta el mismo momento, porque está a medias.</param>
/// <param name="Products">Los vendidos ahora o antes, de más a menos unidades.</param>
public sealed record SalesStatisticsDto(
    SalesPeriodUnit Unit,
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
        var (from, to) = (query.From!.Value, query.To!.Value);
        var days = to.DayNumber - from.DayNumber + 1;
        var unit = SalesPeriods.UnitFor(days);
        var starts = unit.StartsBetween(from, to).Select(day => day.ToDateTime(TimeOnly.MinValue)).ToList();
        var (now, end) = (clock.ToBusinessTime(clock.UtcNow), starts[0].AddDays(days));
        var previousStart = starts[0].AddDays(-days);
        var previousEnd = (now < end ? now : end).AddDays(-days);

        var (since, until) = clock.Range(DateOnly.FromDateTime(previousStart), to);
        var hourly = await sales.GetHourlySales(since, until, query.PickupPointId, cancellationToken);
        var orders = hourly.Orders.ToLookup(item => PeriodOf(item.Hour));
        var units = hourly.Units.ToLookup(item => PeriodOf(item.Hour));
        var isCurrent = starts.Select(start => (DateTime?)start).ToHashSet();

        // El inicio de su periodo; previousStart si es de antes, y null si aún no había pasado esa hora.
        DateTime? PeriodOf(DateTime hour)
        {
            var local = clock.ToBusinessTime(hour);
            return local >= starts[0] ? starts.FindLast(start => start <= local)
                : local < previousEnd ? previousStart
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
            unit,
            [.. starts.Select(start => new SalesPeriodDto(DateOnly.FromDateTime(start), Figures([start])))],
            Figures(isCurrent),
            Figures([previousStart]),
            [.. products]);
    }
}
