using Comgas.Application.Business.Orders.Management;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain.Orders;
using Comgas.Domain.Users;
using Moq;

namespace Comgas.Application.Tests.Business.Orders;

[TestClass]
public sealed class TestManagedOrderAccess
{
    [TestMethod]
    [DataRow(null)]
    [DataRow("no-es-un-código")]
    public async Task WithoutAValidCodeThereIsNoOrder(string? reservationCode)
    {
        var access = new ManagedOrderAccess(Mock.Of<IOrderRepository>(), Mock.Of<IUserRepository>(), Mock.Of<IUserContextProvider>(user => user.Role == UserRole.Administrator));

        await Assert.ThrowsExceptionAsync<NotFoundException>(() => access.Get(reservationCode, CancellationToken.None));
    }
}
