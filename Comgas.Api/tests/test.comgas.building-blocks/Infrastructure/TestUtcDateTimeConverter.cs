using Comgas.BuildingBlocks.Infrastructure.Persistence;

namespace Comgas.BuildingBlocks.Tests.Infrastructure;

[TestClass]
public sealed class TestUtcDateTimeConverter
{
    private static readonly UtcDateTimeConverter Converter = new();

    [TestMethod]
    public void ToProviderKeepsUtcValues()
    {
        var value = new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc);

        Assert.AreEqual(value, Converter.ConvertToProvider(value));
    }

    [TestMethod]
    public void ToProviderTreatsUnspecifiedValuesAsUtc()
    {
        var value = new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Unspecified);

        var stored = (DateTime)Converter.ConvertToProvider(value)!;

        Assert.AreEqual(DateTimeKind.Utc, stored.Kind);
        Assert.AreEqual(value.Ticks, stored.Ticks);
    }

    [TestMethod]
    public void ToProviderConvertsLocalValuesToUtc()
    {
        var value = new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Local);

        Assert.AreEqual(value.ToUniversalTime(), Converter.ConvertToProvider(value));
    }

    [TestMethod]
    public void FromProviderMarksValuesAsUtc()
    {
        var stored = new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Unspecified);

        var value = (DateTime)Converter.ConvertFromProvider(stored)!;

        Assert.AreEqual(DateTimeKind.Utc, value.Kind);
        Assert.AreEqual(stored.Ticks, value.Ticks);
    }
}
