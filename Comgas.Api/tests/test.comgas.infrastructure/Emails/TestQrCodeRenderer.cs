using Comgas.Infrastructure.Orders;

namespace Comgas.Infrastructure.Tests.Emails;

[TestClass]
public sealed class TestQrCodeRenderer
{
    [TestMethod]
    public void TheQrIsDrawnForTheWebAndForTheEmails()
    {
        var renderer = new QrCodeRenderer();

        StringAssert.StartsWith(renderer.Svg("CG1.ABCDEFGHJK.x"), "<svg");
        CollectionAssert.AreEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, renderer.Png("CG1.ABCDEFGHJK.x")[..4]);
    }
}
