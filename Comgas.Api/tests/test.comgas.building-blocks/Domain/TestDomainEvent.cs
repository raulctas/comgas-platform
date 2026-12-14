namespace Comgas.BuildingBlocks.Tests.Domain;

[TestClass]
public sealed class TestDomainEvent
{
    private static readonly DateTime At = new(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void EventsAreNotEagerByDefault()
    {
        var domainEvent = new SampleEvent(At);

        Assert.IsFalse(domainEvent.IsEager);
        Assert.AreEqual(At, domainEvent.OccurredAt);
    }

    [TestMethod]
    public void EagerEventsSayItWhenOverridden()
    {
        Assert.IsTrue(new SampleEagerEvent(At).IsEager);
    }
}
