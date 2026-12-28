using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Sales;
using Comgas.BuildingBlocks.Domain.Time;
using Moq;

namespace Test.Comgas.Application.Business.Sales;

[TestClass]
public sealed class TestSalesStatistics
{
    private static readonly Guid Cylinder = Guid.NewGuid();
    private static readonly Guid Refill = Guid.NewGuid();

    /// <summary>Miércoles 13 de enero de 2027, 10:00 en Cuba (UTC-5).</summary>
    private static readonly DateTime Now = new(2027, 1, 13, 15, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public async Task UpToAMonthGoesByDaysAndThePreviousOnesStopAtTheSameMoment()
    {
        var statistics = await Handle(
            Query(new DateOnly(2027, 1, 12), new DateOnly(2027, 1, 13)),
            At(2027, 1, 13, 14), // hoy
            At(2027, 1, 13, 4), // ayer a las 23:00 en Cuba
            At(2027, 1, 12, 5), // ayer a las 0:00 en Cuba
            At(2027, 1, 11, 14), // justo antes, a tiempo de comparar
            At(2027, 1, 11, 15)); // ya pasó la hora de hoy: no se compara

        Assert.AreEqual(SalesPeriodUnit.Day, statistics.Unit);
        CollectionAssert.AreEqual(new[] { new DateOnly(2027, 1, 12), new DateOnly(2027, 1, 13) }, Starts(statistics));
        CollectionAssert.AreEqual(new[] { 2, 1 }, Orders(statistics));
        Assert.AreEqual((3, 6, 30m), Figures(statistics.Total));
        Assert.AreEqual((1, 2, 10m), Figures(statistics.Previous));
        Assert.AreEqual("USD", statistics.Total.Amount.CurrencyId);
        CollectionAssert.AreEqual(new[] { (Cylinder, 6, 2) }, Products(statistics));
    }

    [TestMethod]
    public async Task UpToHalfAYearGoesByWeeksFromMondayAndTheFirstOneFromItsFirstDay()
    {
        // Del miércoles 2 de diciembre al domingo 3 de enero: 33 días, ya terminados.
        var statistics = await Handle(
            Query(new DateOnly(2026, 12, 2), new DateOnly(2027, 1, 3)),
            At(2027, 1, 4, 4), // domingo a las 23:00 en Cuba
            At(2026, 12, 7, 4), // domingo a las 23:00 en Cuba: la primera semana
            At(2026, 12, 2, 4), // el día antes del primero, a las 23:00: se compara entero
            At(2026, 10, 30, 5));

        Assert.AreEqual(SalesPeriodUnit.Week, statistics.Unit);
        CollectionAssert.AreEqual(
            new[] { new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 14), new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 28) },
            Starts(statistics));
        CollectionAssert.AreEqual(new[] { 1, 0, 0, 0, 1 }, Orders(statistics));
        Assert.AreEqual((2, 4, 20m), Figures(statistics.Previous));
    }

    [TestMethod]
    public async Task LongerPeriodsGoByMonthsAndProductsNoLongerSoldAreShown()
    {
        var statistics = await Handle(
            Query(new DateOnly(2026, 6, 15), new DateOnly(2027, 1, 13)),
            [new HourlyUnits(At(2026, 3, 10, 12), Refill, 4), new HourlyUnits(At(2026, 11, 10, 12), Refill, 1)],
            At(2027, 1, 1, 4), // 31 de diciembre en Cuba
            At(2026, 6, 15, 12));

        Assert.AreEqual(SalesPeriodUnit.Month, statistics.Unit);
        CollectionAssert.AreEqual(
            new[] { new DateOnly(2026, 6, 15), new DateOnly(2026, 7, 1), new DateOnly(2026, 8, 1) },
            Starts(statistics)[..3]);
        CollectionAssert.AreEqual(new[] { 1, 0, 0, 0, 0, 0, 1, 0 }, Orders(statistics));
        Assert.AreEqual((0, 4, 0m), Figures(statistics.Previous));
        CollectionAssert.AreEqual(new[] { (Cylinder, 4, 0), (Refill, 1, 4) }, Products(statistics));
    }

    private static GetSalesStatisticsQuery Query(DateOnly from, DateOnly to) => new() { From = from, To = to };

    private static DateOnly[] Starts(SalesStatisticsDto statistics) => [.. statistics.Periods.Select(period => period.StartsOn)];

    private static int[] Orders(SalesStatisticsDto statistics) => [.. statistics.Periods.Select(period => period.Figures.OrdersQuantity)];

    private static DateTime At(int year, int month, int day, int hour) => new(year, month, day, hour, 0, 0, DateTimeKind.Utc);

    private static (int Orders, int Units, decimal Amount) Figures(SalesFiguresDto figures) => (figures.OrdersQuantity, figures.UnitsQuantity, figures.Amount.Amount);

    private static (Guid, int, int)[] Products(SalesStatisticsDto statistics) =>
        [.. statistics.Products.Select(product => (product.ProductId, product.Quantity, product.PreviousQuantity))];

    private static Task<SalesStatisticsDto> Handle(GetSalesStatisticsQuery query, params DateTime[] paid) => Handle(query, [], paid);

    /// <summary>Cada pedido, de 10 USD y dos cilindros.</summary>
    private static async Task<SalesStatisticsDto> Handle(GetSalesStatisticsQuery query, HourlyUnits[] more, params DateTime[] paid)
    {
        var clock = new Mock<IDateTimeProvider>();
        clock.SetupGet(item => item.UtcNow).Returns(Now);
        clock.Setup(item => item.ToBusinessTime(It.IsAny<DateTime>())).Returns((DateTime utc) => utc.AddHours(-5));
        clock.Setup(item => item.StartOfBusinessDay(It.IsAny<DateOnly>())).Returns((DateOnly day) => day.ToDateTime(new TimeOnly(5, 0), DateTimeKind.Utc));
        var sales = new Mock<ISalesReadRepository>();
        sales.Setup(item => item.GetHourlySales(It.IsAny<DateTime>(), It.IsAny<DateTime>(), query.PickupPointId, It.IsAny<CancellationToken>())).ReturnsAsync(new HourlySales(
            [.. paid.Select(hour => new HourlyOrders(hour, 1, 10))],
            [.. paid.Select(hour => new HourlyUnits(hour, Cylinder, 2)), .. more],
            new Dictionary<Guid, LocalizedTextDto> { [Cylinder] = new("Cilindro", "Cylinder"), [Refill] = new("Recarga", "Refill") }));
        return await new GetSalesStatisticsQueryHandler(sales.Object, clock.Object).Handle(query, CancellationToken.None);
    }
}
