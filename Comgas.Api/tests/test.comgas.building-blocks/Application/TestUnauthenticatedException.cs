using Comgas.BuildingBlocks.Application.Users;

namespace Comgas.BuildingBlocks.Tests.Application;

[TestClass]
public sealed class TestUnauthenticatedException
{
    [TestMethod]
    public void MessageSaysASignedInUserIsRequired()
    {
        Assert.AreEqual("A signed-in user is required.", new UnauthenticatedException().Message);
    }
}
