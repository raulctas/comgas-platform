using System.Globalization;
using Comgas.BuildingBlocks.Infrastructure.Time;
using Microsoft.Extensions.Options;

namespace Comgas.BuildingBlocks.Tests.Infrastructure;

[TestClass]
public sealed class TestSystemDateTimeProvider
{
    [TestMethod]
    public void UtcNowComesFromTheTimeProvider()
    {
        var now = new DateTimeOffset(2026, 12, 15, 3, 0, 0, TimeSpan.Zero);

        var clock = new SystemDateTimeProvider(Options.Create(new BusinessTimeOptions()), new FixedTimeProvider(now));

        Assert.AreEqual(now.UtcDateTime, clock.UtcNow);
        Assert.AreEqual(DateTimeKind.Utc, clock.UtcNow.Kind);
    }

    [TestMethod]
    public void TodayIsTheDateInHavana()
    {
        var clock = new SystemDateTimeProvider(
            Options.Create(new BusinessTimeOptions()),
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 15, 3, 0, 0, TimeSpan.Zero)));

        Assert.AreEqual(new DateOnly(2026, 12, 14), clock.Today);
        Assert.AreEqual(new DateTime(2026, 7, 1, 8, 0, 0), clock.ToBusinessTime(new DateTime(2026, 7, 1, 12, 0, 0, DateTimeKind.Utc)));
    }

    [TestMethod]
    public void TodayUsesTheConfiguredTimeZone()
    {
        var clock = new SystemDateTimeProvider(
            Options.Create(new BusinessTimeOptions { TimeZoneId = "Europe/Madrid" }),
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 14, 23, 30, 0, TimeSpan.Zero)));

        Assert.AreEqual(new DateOnly(2026, 12, 15), clock.Today);
    }

    [TestMethod]
    [DataRow("2024-12-14", "2024-12-14T05:00:00")] // hora de invierno
    [DataRow("2024-07-01", "2024-07-01T04:00:00")] // hora de verano
    [DataRow("2024-03-10", "2024-03-10T05:00:00")] // el reloj pasa de las 0:00 a la 1:00
    [DataRow("2024-11-03", "2024-11-03T04:00:00")] // las 0:00 se repiten: cuenta la primera vez
    public void ABusinessDayStartsAtMidnightInHavana(string day, string expected)
    {
        var clock = new SystemDateTimeProvider(Options.Create(new BusinessTimeOptions()), TimeProvider.System);

        var start = clock.StartOfBusinessDay(DateOnly.Parse(day, CultureInfo.InvariantCulture));

        Assert.AreEqual(DateTime.Parse(expected, CultureInfo.InvariantCulture), start);
        Assert.AreEqual(DateTimeKind.Utc, start.Kind);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
