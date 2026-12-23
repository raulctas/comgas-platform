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

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
