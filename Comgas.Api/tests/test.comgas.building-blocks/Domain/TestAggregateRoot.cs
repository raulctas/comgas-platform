namespace Comgas.BuildingBlocks.Tests.Domain;

[TestClass]
public sealed class TestAggregateRoot
{
    private static readonly DateTime At = new(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void ConstructorAssignsVersion7Id()
    {
        Assert.AreEqual(7, new SampleAggregate().Id.Version);
    }

    [TestMethod]
    public void ConstructorKeepsGivenId()
    {
        var id = Guid.CreateVersion7();

        Assert.AreEqual(id, new SampleAggregate(id).Id);
    }

    [TestMethod]
    public void ConstructorWithoutIdLeavesDefaultIdForMaterialization()
    {
        Assert.AreEqual(0, new MaterializedAggregate().Id);
    }

    [TestMethod]
    public void AddDomainEventKeepsEventsInOrder()
    {
        var aggregate = new SampleAggregate();
        var first = new SampleEvent(At);
        var second = new SampleEagerEvent(At);

        aggregate.Raise(first);
        aggregate.Raise(second);

        CollectionAssert.AreEqual(new object[] { first, second }, aggregate.DomainEvents.ToArray());
    }

    [TestMethod]
    public void AddDomainEventThrowsWhenEventIsNull()
    {
        var aggregate = new SampleAggregate();

        Assert.ThrowsException<ArgumentNullException>(() => aggregate.Raise(null!));
    }

    [TestMethod]
    public void ClearDomainEventsRemovesAllEvents()
    {
        var aggregate = new SampleAggregate();
        aggregate.Raise(new SampleEvent(At));

        aggregate.ClearDomainEvents();

        Assert.AreEqual(0, aggregate.DomainEvents.Count);
    }

    [TestMethod]
    public void DeleteDeletesRootAndChildren()
    {
        var aggregate = new SampleAggregate();
        var child = aggregate.AddChild();

        aggregate.Delete();

        Assert.IsTrue(aggregate.Deleted);
        Assert.IsTrue(child.Deleted);
    }

    [TestMethod]
    public void DeleteSkipsChildrenAlreadyDeleted()
    {
        var aggregate = new SampleAggregate();
        var child = aggregate.AddChild();
        child.Delete();

        aggregate.Delete();

        Assert.AreEqual(1, child.DeleteCalls);
    }

    [TestMethod]
    public void DeleteWorksWithoutChildren()
    {
        var aggregate = new LeafAggregate();

        aggregate.Delete();

        Assert.IsTrue(aggregate.Deleted);
    }
}
