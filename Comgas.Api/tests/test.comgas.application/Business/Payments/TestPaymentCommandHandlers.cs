using Comgas.Application.Business.Orders;
using Comgas.Application.Business.Payments;
using Comgas.Application.Business.Security;
using Comgas.Application.Tests.Business.Orders;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;
using Comgas.Domain.PickupPoints;
using Moq;

namespace Comgas.Application.Tests.Business.Payments;

[TestClass]
public sealed class TestStartOrderPaymentCommandHandler : CommandHandlerTesterBase<StartOrderPaymentCommandHandler>
{
    private readonly Order _order;

    public TestStartOrderPaymentCommandHandler()
    {
        var owner = Guid.CreateVersion7();
        _order = OrderEmailSamples.Order(customerUserId: owner);
        GetMock<IUserContextProvider>().SetupGet(users => users.UserId).Returns(owner);
        GetMock<IOrderRepository>().Setup(orders => orders.FindByReservationCode(_order.ReservationCode, CancellationToken)).ReturnsAsync(_order);
        GetMock<IPaymentRepository>();
        GetMock<IPaymentGateway>().SetupGet(gateway => gateway.IsAvailable).Returns(true);
        GetMock<IPaymentGateway>().SetupGet(gateway => gateway.Provider).Returns(PaymentProvider.Fake);
        GetMock<IPaymentGateway>().Setup(gateway => gateway.Start(It.IsAny<Payment>(), _order.ReservationCode.Value, CancellationToken)).ReturnsAsync(new PaymentRedirectDto("/pagar"));
    }

    private StartOrderPaymentCommand Command => new(_order.ReservationCode.Value, null);

    [TestMethod]
    public async Task HandleCreatesAPendingPaymentForTheTotal()
    {
        var redirect = await Sut.Handle(Command, CancellationToken);

        Assert.AreEqual("/pagar", redirect.Url);
        GetMock<IPaymentRepository>().Verify(payments => payments.Insert(It.Is<Payment>(payment =>
            payment.OrderId == _order.Id && payment.Amount == _order.Total && payment.Status == PaymentStatus.Pending)));
        VerifyCommitted();
    }

    [TestMethod]
    public async Task HandleNeedsAGatewayAndAnOrderWaitingForThePayment()
    {
        GetMock<IPaymentGateway>().SetupGet(gateway => gateway.IsAvailable).Returns(false);
        Assert.AreEqual(ComgasErrors.PaymentNotAvailable, (await Assert.ThrowsExceptionAsync<ConflictException>(() => Sut.Handle(Command, CancellationToken))).ErrorType);

        GetMock<IPaymentGateway>().SetupGet(gateway => gateway.IsAvailable).Returns(true);
        _order.MarkAsPaid(Now, Now, "cifrado", "R-1");
        Assert.AreEqual(ComgasErrors.OrderInvalidStatusTransition, (await Assert.ThrowsExceptionAsync<ConflictException>(() => Sut.Handle(Command, CancellationToken))).ErrorType);

        await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.Handle(new StartOrderPaymentCommand("no-es-un-codigo", null), CancellationToken));
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
        VerifyNotCommitted();
    }
}

[TestClass]
public sealed class TestConfirmPaymentCommandHandler : CommandHandlerTesterBase<ConfirmPaymentCommandHandler>
{
    private static readonly ConfirmPaymentCommand Command = new("cuerpo", new Dictionary<string, string>());
    private readonly Order _order;

    public TestConfirmPaymentCommandHandler()
    {
        // El punto abre los martes de 8 a 16.
        var (order, point) = OrderEmailSamples.OrderAndPoint();
        _order = order;
        GetMock<IPickupPointRepository>().Setup(points => points.GetById(point.Id, CancellationToken)).ReturnsAsync(point);
        GetMock<ISecretProtector>().Setup(protector => protector.Protect(It.IsAny<string>())).Returns<string>(secret => $"cifrado:{secret}");
        GetMock<IPaymentGateway>();
        GetMock<IPaymentRepository>();
        GetMock<IOrderRepository>().Setup(orders => orders.GetById(_order.Id, CancellationToken)).ReturnsAsync(_order);
    }

    [TestMethod]
    public async Task HandlePaysTheOrderOnceAndNotesASecondCharge()
    {
        Notified(true, "R-1");
        await Sut.Handle(Command, CancellationToken);
        await Sut.Handle(Command, CancellationToken);
        Assert.AreEqual((OrderStatus.Paid, Now), (_order.Status, _order.PaidAt));
        StringAssert.StartsWith(_order.ProtectedPickupCode, $"cifrado:CG1.{_order.ReservationCode.Value}.");
        Assert.IsTrue(_order.PickupAvailableFrom >= Now.AddDays(1));
        VerifyCommitted();

        Notified(true, "R-2");
        await Sut.Handle(Command, CancellationToken);
        StringAssert.Contains(_order.Events[^1].Note, "otra vez: hay que devolver el pago R-2");
        VerifyCommitted(Times.Exactly(2));
    }

    [TestMethod]
    public async Task HandleNotesAChargeThatArrivesAfterTheOrderExpired()
    {
        _order.ExpireUnpaid(Now);
        Notified(true, "R-3");

        await Sut.Handle(Command, CancellationToken);

        Assert.AreEqual(OrderStatus.Cancelled, _order.Status);
        StringAssert.Contains(_order.Events[^1].Note, "ya cancelado: hay que devolver el pago R-3");
    }

    [TestMethod]
    public async Task HandleKeepsTheOrderWaitingWhenThePaymentIsRejected()
    {
        Notified(false, "R-1");

        await Sut.Handle(Command, CancellationToken);

        Assert.AreEqual(OrderStatus.Placed, _order.Status);
        VerifyCommitted();
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }

    private void Notified(bool succeeded, string reference)
    {
        var payment = Payment.Start(_order.Id, _order.Total, PaymentProvider.Fake);
        GetMock<IPaymentRepository>().Setup(payments => payments.GetById(payment.Id, CancellationToken)).ReturnsAsync(payment);
        GetMock<IPaymentGateway>().Setup(gateway => gateway.ReadNotification(Command.Body, Command.Headers)).Returns(new PaymentNotification(payment.Id, succeeded, reference, payment.Amount, "{}"));
    }
}
