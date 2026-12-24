using Comgas.Application.Business.Orders;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain.Orders;
using Moq;

namespace Comgas.Application.Tests.Business.Orders;

[TestClass]
public sealed class TestExpireUnpaidOrdersCommandHandler : CommandHandlerTesterBase<ExpireUnpaidOrdersCommandHandler>
{
    [TestMethod]
    public async Task HandleCancelsTheOrdersThatWaitedADayWithoutAPaymentInProgress()
    {
        var order = OrderEmailSamples.Order();
        GetMock<IOrderRepository>().Setup(orders => orders.GetUnpaid(Now.AddHours(-24), Now.AddMinutes(-30), 100, CancellationToken)).ReturnsAsync([order]);

        Assert.AreEqual(new ExpireUnpaidOrdersResult(1), await Sut.Handle(new ExpireUnpaidOrdersCommand(), CancellationToken));

        Assert.AreEqual(OrderStatus.Cancelled, order.Status);
        VerifyCommitted();
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }
}
