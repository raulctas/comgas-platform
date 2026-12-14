using Comgas.BuildingBlocks.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Integration.Tests.Samples;

[TestClass]
public sealed class TestUnitOfWork : SampleTesterBase
{
    [TestMethod]
    public async Task CommitFillsCreationAuditAndDispatchesEagerEventsBeforeSaving()
    {
        var order = SampleOrder.Place(UniqueCode(), "First", 105m, Now);
        await using (var context = NewContext())
        {
            context.SampleOrders.Add(order);
            await NewUnitOfWork(context).CommitAsync(CancellationToken);
        }

        Assert.AreEqual(2, DispatchedEvents.Count);
        Assert.IsInstanceOfType<SampleOrderPlacing>(DispatchedEvents[0].Event);
        Assert.IsTrue(DispatchedEvents[0].Eager);
        CollectionAssert.AreEqual(new[] { EntityState.Added }, DispatchedEvents[0].OrderStates);
        Assert.IsInstanceOfType<SampleOrderPlaced>(DispatchedEvents[1].Event);
        Assert.IsFalse(DispatchedEvents[1].Eager);
        CollectionAssert.AreEqual(new[] { EntityState.Unchanged }, DispatchedEvents[1].OrderStates);
        Assert.AreEqual(0, order.DomainEvents.Count);

        await using var check = NewContext();
        var saved = await check.SampleOrders.SingleAsync(entity => entity.Id == order.Id, CancellationToken);
        Assert.AreEqual(Now, saved.CreatedAt);
        Assert.AreEqual(UserId, saved.CreatedBy);
        Assert.IsNull(saved.UpdatedAt);
        Assert.AreEqual(0, saved.RowVersion);
    }

    [TestMethod]
    public async Task CommitFillsUpdateAuditAndIncrementsRowVersion()
    {
        var order = await SaveNewOrder();

        await Change(order.Id, entity => entity.Rename("Second"));
        await Change(order.Id, entity => entity.Rename("Third"));

        await using var check = NewContext();
        var saved = await check.SampleOrders.SingleAsync(entity => entity.Id == order.Id, CancellationToken);
        Assert.AreEqual("Third", saved.Title);
        Assert.AreEqual(Now, saved.UpdatedAt);
        Assert.AreEqual(UserId, saved.UpdatedBy);
        Assert.AreEqual(2, saved.RowVersion);
    }

    [TestMethod]
    public async Task CommitSavesChangesInsideComplexTypes()
    {
        var order = await SaveNewOrder();

        await Change(order.Id, entity => entity.Reprice(39m));

        await using var check = NewContext();
        var saved = await check.SampleOrders.SingleAsync(entity => entity.Id == order.Id, CancellationToken);
        Assert.AreEqual(new SamplePrice(39m, "USD"), saved.Price);
        Assert.AreEqual(1, saved.RowVersion);
    }

    [TestMethod]
    public async Task DeleteMarksRootAndChildrenAndHidesThem()
    {
        var order = new SampleOrder(UniqueCode(), "With lines", 145m);
        order.AddLine("Cylinder");
        order.AddLine("Module");
        await using (var context = NewContext())
        {
            context.SampleOrders.Add(order);
            await NewUnitOfWork(context).CommitAsync(CancellationToken);
        }

        await Change(order.Id, entity => entity.Delete());

        await using var check = NewContext();
        Assert.IsNull(await check.SampleOrders.FirstOrDefaultAsync(entity => entity.Id == order.Id, CancellationToken));
        var deleted = await check.SampleOrders.IgnoreQueryFilters().Include(entity => entity.Lines)
            .SingleAsync(entity => entity.Id == order.Id, CancellationToken);
        Assert.IsTrue(deleted.Deleted);
        Assert.AreEqual(Now, deleted.DeletedAt);
        Assert.AreEqual(UserId, deleted.DeletedBy);
        Assert.AreEqual(2, deleted.Lines.Count);
        Assert.IsTrue(deleted.Lines.All(line => line.Deleted && line.DeletedAt == Now));
    }

    [TestMethod]
    public async Task ChangingADeletedEntityKeepsItsDeletionAudit()
    {
        var order = await SaveNewOrder();
        await Change(order.Id, entity => entity.Delete());

        await using (var context = NewContext())
        {
            var deleted = await context.SampleOrders.IgnoreQueryFilters().SingleAsync(entity => entity.Id == order.Id, CancellationToken);
            deleted.Rename("Renamed after deletion");
            await NewUnitOfWork(context).CommitAsync(CancellationToken);
        }

        await using var check = NewContext();
        var saved = await check.SampleOrders.IgnoreQueryFilters().SingleAsync(entity => entity.Id == order.Id, CancellationToken);
        Assert.IsTrue(saved.Deleted);
        Assert.AreEqual(Now, saved.DeletedAt);
        Assert.AreEqual("Renamed after deletion", saved.Title);
        Assert.AreEqual(2, saved.RowVersion);
    }

    [TestMethod]
    public async Task PhysicalDeleteIsRejected()
    {
        var order = await SaveNewOrder();

        await using (var context = NewContext())
        {
            var loaded = await context.SampleOrders.SingleAsync(entity => entity.Id == order.Id, CancellationToken);
            context.SampleOrders.Remove(loaded);

            var exception = await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => NewUnitOfWork(context).CommitAsync(CancellationToken));
            StringAssert.StartsWith(exception.Message, "SampleOrder cannot be physically deleted");
        }

        await using var check = NewContext();
        Assert.IsNotNull(await check.SampleOrders.FirstOrDefaultAsync(entity => entity.Id == order.Id, CancellationToken));
    }

    [TestMethod]
    public async Task ConcurrentChangesAreRejected()
    {
        var order = await SaveNewOrder();
        await using var first = NewContext();
        await using var second = NewContext();
        var firstCopy = await first.SampleOrders.SingleAsync(entity => entity.Id == order.Id, CancellationToken);
        var secondCopy = await second.SampleOrders.SingleAsync(entity => entity.Id == order.Id, CancellationToken);

        firstCopy.Rename("From the first manager");
        await NewUnitOfWork(first).CommitAsync(CancellationToken);
        secondCopy.Rename("From the second manager");
        var exception = await Assert.ThrowsExceptionAsync<ConcurrentUpdateException>(() => NewUnitOfWork(second).CommitAsync(CancellationToken));

        Assert.AreEqual(nameof(SampleOrder), exception.EntityName);
        Assert.AreEqual(order.Id.ToString(), exception.Key);
    }

    [TestMethod]
    public async Task LateEventHandlersSaveInTheSameTransaction()
    {
        var order = SampleOrder.Place(UniqueCode(), "With note", 105m, Now);
        var text = $"Placed {order.Code}";
        OnLateEvent = (context, _) =>
        {
            context.SampleNotes.Add(new SampleNote(text));
            return Task.CompletedTask;
        };

        await using (var context = NewContext())
        {
            context.SampleOrders.Add(order);
            await NewUnitOfWork(context).CommitAsync(CancellationToken);
        }

        await using var check = NewContext();
        var note = await check.SampleNotes.SingleAsync(entity => entity.Text == text, CancellationToken);
        Assert.AreEqual(Now, note.CreatedAt);
    }

    [TestMethod]
    public async Task FailingLateHandlerRollsEverythingBack()
    {
        var order = SampleOrder.Place(UniqueCode(), "Rolled back", 105m, Now);
        OnLateEvent = (_, _) => throw new InvalidOperationException("The outbox is broken.");

        await using (var context = NewContext())
        {
            context.SampleOrders.Add(order);
            await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => NewUnitOfWork(context).CommitAsync(CancellationToken));
        }

        await using var check = NewContext();
        Assert.IsNull(await check.SampleOrders.IgnoreQueryFilters().FirstOrDefaultAsync(entity => entity.Id == order.Id, CancellationToken));
    }

    [TestMethod]
    public async Task DeletedRecordDoesNotBlockItsUniqueCode()
    {
        var code = UniqueCode();
        var first = await SaveNewOrder(code);
        await Change(first.Id, entity => entity.Delete());

        var second = await SaveNewOrder(code);

        await using var context = NewContext();
        context.SampleOrders.Add(new SampleOrder(code, "Duplicate", 1m));
        await Assert.ThrowsExceptionAsync<DbUpdateException>(() => NewUnitOfWork(context).CommitAsync(CancellationToken));
        Assert.AreNotEqual(first.Id, second.Id);
    }

    [TestMethod]
    public async Task Version7GuidsKeepCreationOrderInMySql()
    {
        var prefix = UniqueCode()[..12];
        var start = new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);
        var ids = Enumerable.Range(0, 3).Select(minute => Guid.CreateVersion7(start.AddMinutes(minute))).ToArray();
        await using (var context = NewContext())
        {
            context.SampleOrders.AddRange(
                new SampleOrder(ids[2], $"{prefix}-c", "Third", 1m),
                new SampleOrder(ids[0], $"{prefix}-a", "First", 1m),
                new SampleOrder(ids[1], $"{prefix}-b", "Second", 1m));
            await NewUnitOfWork(context).CommitAsync(CancellationToken);
        }

        await using var check = NewContext();
        var ordered = await check.SampleOrders.Where(entity => entity.Code.StartsWith(prefix))
            .OrderBy(entity => entity.Id).Select(entity => entity.Id).ToListAsync(CancellationToken);

        CollectionAssert.AreEqual(ids, ordered);
    }

    [TestMethod]
    public async Task InstantsAreReadBackAsUtc()
    {
        var order = await SaveNewOrder();

        await Change(order.Id, entity => entity.Ship(new DateTime(2026, 12, 15, 9, 0, 0, DateTimeKind.Unspecified)));

        await using var check = NewContext();
        var saved = await check.SampleOrders.SingleAsync(entity => entity.Id == order.Id, CancellationToken);
        Assert.AreEqual(DateTimeKind.Utc, saved.ShippedAt!.Value.Kind);
        Assert.AreEqual(new DateTime(2026, 12, 15, 9, 0, 0, DateTimeKind.Utc), saved.ShippedAt);
        Assert.AreEqual(DateTimeKind.Utc, saved.CreatedAt.Kind);
    }

    [TestMethod]
    public async Task ExplicitQueryFiltersAreKeptAndDerivedTypesShareThem()
    {
        var visible = new SampleNote($"visible {UniqueCode()}");
        var urgent = new SampleUrgentNote($"urgent {UniqueCode()}");
        await using (var context = NewContext())
        {
            context.SampleNotes.AddRange(visible, urgent, new SampleNote("hidden"));
            await NewUnitOfWork(context).CommitAsync(CancellationToken);
        }

        await using var check = NewContext();
        var texts = await check.SampleNotes.Select(note => note.Text).ToListAsync(CancellationToken);

        CollectionAssert.Contains(texts, visible.Text);
        CollectionAssert.Contains(texts, urgent.Text);
        CollectionAssert.DoesNotContain(texts, "hidden");
        Assert.IsInstanceOfType<SampleUrgentNote>(await check.SampleNotes.SingleAsync(note => note.Text == urgent.Text, CancellationToken));
    }

    [TestMethod]
    public async Task EntitiesWithoutAuditingAreSavedAsTheyAre()
    {
        var key = UniqueCode();
        await using (var context = NewContext())
        {
            context.SampleSettings.Add(new SampleSetting(key, "on"));
            await NewUnitOfWork(context).CommitAsync(CancellationToken);
        }

        await using var check = NewContext();
        Assert.AreEqual("on", (await check.SampleSettings.SingleAsync(setting => setting.Key == key, CancellationToken)).Value);
    }

    private async Task<SampleOrder> SaveNewOrder(string? code = null)
    {
        var order = new SampleOrder(code ?? UniqueCode(), "First", 105m);
        await using var context = NewContext();
        context.SampleOrders.Add(order);
        await NewUnitOfWork(context).CommitAsync(CancellationToken);
        return order;
    }

    private async Task Change(Guid id, Action<SampleOrder> change)
    {
        await using var context = NewContext();
        var order = await context.SampleOrders.Include(entity => entity.Lines).SingleAsync(entity => entity.Id == id, CancellationToken);
        change(order);
        await NewUnitOfWork(context).CommitAsync(CancellationToken);
    }
}
