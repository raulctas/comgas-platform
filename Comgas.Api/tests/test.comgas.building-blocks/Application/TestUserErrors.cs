using Comgas.BuildingBlocks.Application.Users;

namespace Comgas.BuildingBlocks.Tests.Application;

[TestClass]
public sealed class TestUserErrors
{
    [TestMethod]
    public void UnauthenticatedMessageSaysASignedInUserIsRequired()
    {
        Assert.AreEqual("A signed-in user is required.", new UnauthenticatedException().Message);
    }
}
