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
    [DataRow(-1)]
    [DataRow(SalesQuota.MaxQuantity + 1)]
    public void TheQuantityHasLimits(int quantity)
    {
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => new SalesQuota(Guid.Empty, Guid.Empty, quantity));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => new SalesQuota(Guid.Empty, Guid.Empty, 1).ChangeTo(quantity));
    }
}
