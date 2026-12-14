using System.Linq.Expressions;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Paging;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Integration.Tests.Samples;

[TestClass]
public sealed class TestRepositories : SampleTesterBase
{
    [TestMethod]
    public async Task GetByIdReturnsTheAggregateWithItsChildren()
    {
        var order = await Save(Order(lines: 2));
        await using var context = NewContext();

        var loaded = await new SampleOrderRepository(context).GetById(order.Id, CancellationToken);

        Assert.AreEqual(order.Code, loaded.Code);
        Assert.AreEqual(2, loaded.Lines.Count);
    }

    [TestMethod]
    public async Task RepositoriesWithoutChildrenUseTheDefaultQuery()
    {
        var customer = new SampleCustomer($"Customer {UniqueCode()}");
        await using (var context = NewContext())
        {
            new SampleCustomerRepository(context).Insert(customer);
            await NewUnitOfWork(context).CommitAsync(CancellationToken);
        }

        await using var check = NewContext();

        Assert.AreEqual(customer.Name, (await new SampleCustomerRepository(check).GetById(customer.Id, CancellationToken)).Name);
    }

    [TestMethod]
    public async Task GetByIdThrowsNotFoundWhenMissingOrDeleted()
    {
        var deleted = await Save(Order());
        await using (var context = NewContext())
        {
            await new SampleOrderRepository(context).DeleteById(deleted.Id, CancellationToken);
            await NewUnitOfWork(context).CommitAsync(CancellationToken);
        }

        await using var check = NewContext();
        var repository = new SampleOrderRepository(check);
        var missing = await Assert.ThrowsExceptionAsync<NotFoundException>(() => repository.GetById(Guid.CreateVersion7(), CancellationToken));
        await Assert.ThrowsExceptionAsync<NotFoundException>(() => repository.GetById(deleted.Id, CancellationToken));
        Assert.AreEqual(nameof(SampleOrder), missing.EntityName);
        Assert.IsNull(await repository.FindById(deleted.Id, CancellationToken));
    }

    [TestMethod]
    public async Task GetByIdsReturnsOnlyTheRequestedAggregates()
    {
        var first = await Save(Order());
        var second = await Save(Order());
        await Save(Order());
        await using var context = NewContext();

        var loaded = await new SampleOrderRepository(context).GetByIds([first.Id, second.Id], CancellationToken);

        CollectionAssert.AreEquivalent(new[] { first.Id, second.Id }, loaded.Select(order => order.Id).ToArray());
    }

    [TestMethod]
    public async Task InsertAddsTheAggregate()
    {
        var order = Order();
        await using (var context = NewContext())
        {
            new SampleOrderRepository(context).Insert(order);
            await NewUnitOfWork(context).CommitAsync(CancellationToken);
        }

        await using var check = NewContext();
        Assert.IsNotNull(await new SampleOrderRepository(check).FindById(order.Id, CancellationToken));
    }

    [TestMethod]
    public async Task UpdateAttachesAnAggregateLoadedElsewhere()
    {
        var order = await Save(Order());
        SampleOrder detached;
        await using (var reader = NewContext())
        {
            detached = await reader.SampleOrders.AsNoTracking().SingleAsync(entity => entity.Id == order.Id, CancellationToken);
        }

        detached.Rename("Changed outside");
        await using (var context = NewContext())
        {
            new SampleOrderRepository(context).Update(detached);
            await NewUnitOfWork(context).CommitAsync(CancellationToken);
        }

        await using var check = NewContext();
        Assert.AreEqual("Changed outside", (await new SampleOrderRepository(check).GetById(order.Id, CancellationToken)).Title);
    }

    [TestMethod]
    public async Task UpdateKeepsAnAggregateAlreadyTracked()
    {
        var order = await Save(Order());
        await using (var context = NewContext())
        {
            var repository = new SampleOrderRepository(context);
            var tracked = await repository.GetById(order.Id, CancellationToken);
            tracked.Rename("Changed inside");
            repository.Update(tracked);
            Assert.AreEqual(EntityState.Modified, context.Entry(tracked).State);
            await NewUnitOfWork(context).CommitAsync(CancellationToken);
        }

        await using var check = NewContext();
        Assert.AreEqual("Changed inside", (await new SampleOrderRepository(check).GetById(order.Id, CancellationToken)).Title);
    }

    [TestMethod]
    public async Task RepositoryRejectsNullArguments()
    {
        await using var context = NewContext();
        var repository = new SampleOrderRepository(context);

        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => repository.GetByIds(null!, CancellationToken));
        Assert.ThrowsException<ArgumentNullException>(() => repository.Update(null!));
    }

    [TestMethod]
    public async Task ReadOnlyRepositoryDoesNotTrack()
    {
        await Save(Order());
        await using var context = NewContext();
        var repository = new SampleOrderReadRepository(context);

        var orders = await repository.GetAll(CancellationToken);

        Assert.IsTrue(orders.Count > 0);
        Assert.IsFalse(orders.Any(order => repository.IsTracked(context, order)));
    }

    [TestMethod]
    public async Task ToPagedEnumerableSortsPagesAndCounts()
    {
        var prefix = UniqueCode()[..10];
        foreach (var (suffix, amount) in new[] { ("b", 39m), ("a", 105m), ("c", 20m) })
        {
            await Save(new SampleOrder($"{prefix}{suffix}", suffix, amount));
        }

        await using var context = NewContext();
        var repository = new SampleOrderReadRepository(context);

        var byCode = await repository.Search(new SampleOrderFilters { CodePrefix = prefix, PageSize = 2 }, CancellationToken);
        var byAmountDescending = await repository.Search(
            new SampleOrderFilters { CodePrefix = prefix, SortBy = "AMOUNT", SortDirection = SortDirection.Descending, PageIndex = 1, PageSize = 2 },
            CancellationToken);

        CollectionAssert.AreEqual(new[] { "a", "b" }, byCode.Select(order => order.Title).ToArray());
        Assert.AreEqual(3, byCode.TotalCount);
        Assert.AreEqual(2, byCode.TotalPages);
        CollectionAssert.AreEqual(new[] { "c" }, byAmountDescending.Select(order => order.Title).ToArray());
        Assert.AreEqual(1, byAmountDescending.PageIndex);
    }

    [TestMethod]
    public async Task ToPagedEnumerableRejectsUnknownOrMissingSortFields()
    {
        await using var context = NewContext();
        var repository = new SampleOrderReadRepository(context);

        await Assert.ThrowsExceptionAsync<ArgumentException>(
            () => repository.Search(new SampleOrderFilters { SortBy = "nationalId" }, CancellationToken));
        await Assert.ThrowsExceptionAsync<ArgumentException>(
            () => repository.SearchWith(new SampleOrderFilters(), new Dictionary<string, Expression<Func<SampleOrder, object?>>>(), CancellationToken));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    public async Task ToPagedEnumerableRejectsNullArguments(int which)
    {
        await using var context = NewContext();

        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => new SampleOrderReadRepository(context).SearchWithNulls(which, CancellationToken));
    }

    private static SampleOrder Order(int lines = 0)
    {
        var order = new SampleOrder(UniqueCode(), "Order", 105m);
        for (var line = 0; line < lines; line++)
        {
            order.AddLine($"Product {line}");
        }

        return order;
    }

    private async Task<SampleOrder> Save(SampleOrder order)
    {
        await using var context = NewContext();
        context.SampleOrders.Add(order);
        await NewUnitOfWork(context).CommitAsync(CancellationToken);
        return order;
    }
}
