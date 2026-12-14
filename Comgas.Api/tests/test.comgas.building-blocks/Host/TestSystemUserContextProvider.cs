using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Host.Users;

namespace Comgas.BuildingBlocks.Tests.Host;

[TestClass]
public sealed class TestSystemUserContextProvider
{
    [TestMethod]
    public void SystemHasNoUser()
    {
        var user = new SystemUserContextProvider();

        Assert.IsNull(user.UserId);
        Assert.IsNull(user.Role);
        Assert.IsFalse(user.IsAuthenticated);
        Assert.ThrowsException<UnauthenticatedException>(() => user.GetRequiredUserId());
    }
}
