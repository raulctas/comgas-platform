using Comgas.BuildingBlocks.Infrastructure.Persistence;

namespace Comgas.BuildingBlocks.Tests.Infrastructure;

[TestClass]
public sealed class TestDatabaseNames
{
    [TestMethod]
    [DataRow("HolderPhone", "Holder_Phone")]
    [DataRow("Deleted", "Deleted")]
    [DataRow("NationalId", "National_ID")]
    [DataRow("IdempotencyKey", "Idempotency_Key")]
    [DataRow("ElectronicNCF", "Electronic_NCF")]
    [DataRow("Is2FAEnabled", "Is2_FA_Enabled")]
    [DataRow("OrderStatus", "Order_Status")]
    public void PascalSnakeSplitsWordsAndCapitalizesId(string name, string expected)
    {
        Assert.AreEqual(expected, DatabaseNames.PascalSnake(name));
    }

    [TestMethod]
    [DataRow("OrderStatus", "OrderStatuses")]
    [DataRow("Category", "Categories")]
    [DataRow("WeekDay", "WeekDays")]
    [DataRow("OrderLine", "OrderLines")]
    [DataRow("y", "ys")]
    public void PluralizeFollowsEnglishRules(string name, string expected)
    {
        Assert.AreEqual(expected, DatabaseNames.Pluralize(name));
    }

    [TestMethod]
    [DataRow("ReadyForPickup", "Ready for pickup")]
    [DataRow("Paid", "Paid")]
    [DataRow("WhatsApp", "Whats app")]
    [DataRow("SendNCFNow", "Send NCF now")]
    [DataRow("PayAFee", "Pay a fee")]
    public void HumanizeWritesASentence(string name, string expected)
    {
        Assert.AreEqual(expected, DatabaseNames.Humanize(name));
    }

    [TestMethod]
    public void NamesMustNotBeEmpty()
    {
        Assert.ThrowsException<ArgumentException>(() => DatabaseNames.PascalSnake(string.Empty));
        Assert.ThrowsException<ArgumentException>(() => DatabaseNames.Pluralize(string.Empty));
        Assert.ThrowsException<ArgumentException>(() => DatabaseNames.Humanize(string.Empty));
    }
}
