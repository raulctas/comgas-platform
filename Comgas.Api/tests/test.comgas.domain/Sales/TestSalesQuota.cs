using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain.Sales;

namespace Comgas.Domain.Tests.Sales;

[TestClass]
public sealed class TestSalesQuota
{
    [TestMethod]
    public void EveryChangeKeepsBeforeAndAfter()
    {
        var quota = new SalesQuota(Guid.CreateVersion7(), Guid.CreateVersion7(), 5);

        quota.ChangeTo(5);
        quota.ChangeTo(0);

        Assert.AreEqual(0, quota.AvailableQuantity);
        Assert.AreEqual((0, true, true), (quota.RowVersion, quota.PickupPointId != Guid.Empty, quota.ProductId != Guid.Empty));
        CollectionAssert.AreEqual(new (int?, int)[] { (null, 5), (5, 0) }, quota.Changes.Select(change => (change.QuantityFrom, change.QuantityTo)).ToArray());
        Assert.IsTrue(quota.Changes.All(change => change.SalesQuotaId == quota.Id));
        Assert.ThrowsException<ComgasException>(() => quota.Changes[0].Delete());
    }

    [TestMethod]
    public void TheDateIsKeptOnlyWhileNothingIsLeft()
    {
        var date = new DateOnly(2027, 1, 5);
        Assert.IsNull(new SalesQuota(Guid.Empty, Guid.Empty, 5, date).BackOnSaleOn);
        var withoutDate = new SalesQuota(Guid.Empty, Guid.Empty, 0);
        withoutDate.ChangeTo(0, date);
        Assert.AreEqual(date, withoutDate.BackOnSaleOn);
        var quota = new SalesQuota(Guid.Empty, Guid.Empty, 0, date);
        Assert.AreEqual(date, quota.BackOnSaleOn);

        quota.ChangeTo(0, date);
        quota.ChangeTo(0, date.AddDays(1));
        quota.ChangeTo(4, date);

        Assert.IsNull(quota.BackOnSaleOn);
        CollectionAssert.AreEqual(new DateOnly?[] { date, date.AddDays(1), null }, quota.Changes.Select(change => change.BackOnSaleOn).ToArray());
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(SalesQuota.MaxQuantity + 1)]
    public void TheQuantityHasLimits(int quantity)
    {
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => new SalesQuota(Guid.Empty, Guid.Empty, quantity));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => new SalesQuota(Guid.Empty, Guid.Empty, 1).ChangeTo(quantity));
    }
}
