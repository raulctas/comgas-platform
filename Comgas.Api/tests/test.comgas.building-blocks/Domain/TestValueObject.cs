namespace Comgas.BuildingBlocks.Tests.Domain;

[TestClass]
public sealed class TestValueObject
{
    [TestMethod]
    public void EqualsReturnsTrueWhenComponentsMatch()
    {
        var left = new SampleMoney(105m, "USD");
        var right = new SampleMoney(105m, "USD");

        Assert.IsTrue(left.Equals(right));
        Assert.IsTrue(left == right);
        Assert.IsFalse(left != right);
        Assert.AreEqual(left.GetHashCode(), right.GetHashCode());
    }

    [TestMethod]
    [DataRow(39, "USD")]
    [DataRow(105, "EUR")]
    public void EqualsReturnsFalseWhenAComponentDiffers(int amount, string currency)
    {
        var left = new SampleMoney(105m, "USD");
        var right = new SampleMoney(amount, currency);

        Assert.IsFalse(left.Equals(right));
        Assert.IsTrue(left != right);
    }

    [TestMethod]
    public void EqualsReturnsFalseWhenTypeDiffers()
    {
        Assert.IsFalse(new SampleMoney(105m, "USD").Equals(new OtherValueObject(105m, "USD")));
    }

    [TestMethod]
    public void EqualsReturnsFalseWhenOtherIsNotAValueObject()
    {
        var money = new SampleMoney(105m, "USD");

        Assert.IsFalse(money.Equals((object)"105 USD"));
        Assert.IsFalse(money.Equals(null));
    }

    [TestMethod]
    public void EqualityOperatorsHandleNulls()
    {
        SampleMoney? none = null;
        var money = new SampleMoney(105m, "USD");

        Assert.IsTrue(none == null);
        Assert.IsFalse(none == money);
        Assert.IsFalse(money == none);
        Assert.IsTrue(none != money);
    }
}
