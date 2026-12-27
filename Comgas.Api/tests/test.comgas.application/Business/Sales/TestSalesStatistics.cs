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
    public async Task WeeksStartOnMondayInCubaAndThePreviousOnesStopAtTheSameMoment()
    {
        var statistics = await Handle(
            new GetSalesStatisticsQuery { Unit = SalesPeriodUnit.Week, Periods = 2 },
            At(2027, 1, 13, 14), // esta semana
            At(2027, 1, 11, 4), // domingo a las 23:00 en Cuba: la semana pasada
            At(2027, 1, 4, 5), // lunes a las 0:00 en Cuba
            At(2026, 12, 30, 14), // justo antes, a tiempo de comparar
            At(2026, 12, 30, 15), // ya pasó la hora de hoy: no se compara
            At(2026, 12, 21, 4)); // más antiguo

        CollectionAssert.AreEqual(new[] { new DateOnly(2027, 1, 4), new DateOnly(2027, 1, 11) }, statistics.Periods.Select(period => period.StartsOn).ToArray());
        CollectionAssert.AreEqual(new[] { 2, 1 }, statistics.Periods.Select(period => period.Figures.OrdersQuantity).ToArray());
        Assert.AreEqual((3, 6, 30m), Figures(statistics.Total));
        Assert.AreEqual((1, 2, 10m), Figures(statistics.Previous));
        Assert.AreEqual("USD", statistics.Total.Amount.CurrencyId);
        CollectionAssert.AreEqual(new[] { (Cylinder, 6, 2) }, Products(statistics));
    }

    [TestMethod]
    public async Task MonthsWithoutSalesAreShownAndProductsNoLongerSoldToo()
    {
        var statistics = await Handle(
            new GetSalesStatisticsQuery { Unit = SalesPeriodUnit.Month, Periods = 3 },
            [new HourlyUnits(At(2026, 9, 10, 12), Refill, 4), new HourlyUnits(At(2026, 11, 10, 12), Refill, 1)],
            At(2027, 1, 1, 4), // 31 de diciembre en Cuba
            At(2026, 11, 1, 12));

        CollectionAssert.AreEqual(
            new[] { new DateOnly(2026, 11, 1), new DateOnly(2026, 12, 1), new DateOnly(2027, 1, 1) },
            statistics.Periods.Select(period => period.StartsOn).ToArray());
        CollectionAssert.AreEqual(new[] { 1, 1, 0 }, statistics.Periods.Select(period => period.Figures.OrdersQuantity).ToArray());
        Assert.AreEqual((0, 4, 0m), Figures(statistics.Previous));
        CollectionAssert.AreEqual(new[] { (Cylinder, 4, 0), (Refill, 1, 4) }, Products(statistics));
    }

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
        var sales = new Mock<ISalesReadRepository>();
        sales.Setup(item => item.GetHourlySales(It.IsAny<DateTime>(), query.PickupPointId, It.IsAny<CancellationToken>())).ReturnsAsync(new HourlySales(
            [.. paid.Select(hour => new HourlyOrders(hour, 1, 10))],
            [.. paid.Select(hour => new HourlyUnits(hour, Cylinder, 2)), .. more],
            new Dictionary<Guid, LocalizedTextDto> { [Cylinder] = new("Cilindro", "Cylinder"), [Refill] = new("Recarga", "Refill") }));
        return await new GetSalesStatisticsQueryHandler(sales.Object, clock.Object).Handle(query, CancellationToken.None);
    }
}
