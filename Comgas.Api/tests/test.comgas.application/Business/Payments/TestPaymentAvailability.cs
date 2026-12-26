using Comgas.Application.Business.Payments;
using Comgas.Application.Tests.Business.Orders;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.Domain.Orders;
using Comgas.Domain.Users;
using Moq;

namespace Comgas.Application.Tests.Business.Payments;

/// <summary>Pagar sin pasarela para todos: solo la cuenta de prueba, con su sesión y para sus pedidos de prueba.</summary>
[TestClass]
public sealed class TestPaymentAvailability
{
    private readonly Mock<IPaymentGateway> _gateway = new();
    private readonly Mock<IUserRepository> _accounts = new();
    private readonly Mock<IUserContextProvider> _users = new();
    private readonly User _tester = Customer("prueba@example.com");
    private readonly User _other = Customer("otra@example.com");
    private readonly PaymentAvailability _sut;

    public TestPaymentAvailability()
    {
        _sut = new PaymentAvailability(_gateway.Object, _accounts.Object, _users.Object);
        _gateway.SetupGet(gateway => gateway.TestAccountEmail).Returns("Prueba@example.com");
        SignIn(_tester);
    }

    [TestMethod]
    public async Task TheTestAccountOnlyPaysItsTestOrders()
    {
        var order = OrderEmailSamples.Order(customerUserId: _tester.Id);
        Assert.IsTrue(await _sut.IsAvailableToCurrentUser(CancellationToken.None));
        Assert.IsFalse(await _sut.IsAvailableFor(order, CancellationToken.None), "Se hizo sin ser de prueba.");
        order.MarkAsTest();
        Assert.IsTrue(await _sut.IsAvailableFor(order, CancellationToken.None));

        _gateway.SetupGet(gateway => gateway.TestAccountEmail).Returns((string?)null);
        Assert.IsFalse(await _sut.IsAvailableToCurrentUser(CancellationToken.None));
        Assert.IsFalse(await _sut.IsAvailableFor(order, CancellationToken.None), "Al quitar la cuenta se apaga.");
    }

    [TestMethod]
    public async Task NobodyElsePays()
    {
        var order = OrderEmailSamples.Order(customerUserId: _tester.Id);
        order.MarkAsTest();

        SignIn(_other);
        Assert.IsFalse(await _sut.IsAvailableToCurrentUser(CancellationToken.None));
        Assert.IsFalse(await _sut.IsAvailableFor(order, CancellationToken.None));
        var own = OrderEmailSamples.Order(customerUserId: _other.Id);
        own.MarkAsTest();
        Assert.IsFalse(await _sut.IsAvailableFor(own, CancellationToken.None));

        _users.SetupGet(users => users.UserId).Returns((Guid?)null);
        Assert.IsFalse(await _sut.IsAvailableToCurrentUser(CancellationToken.None));
        Assert.IsFalse(await _sut.IsAvailableFor(order, CancellationToken.None), "El enlace del pedido, sin la sesión, no basta.");
        var nobodys = OrderEmailSamples.Order();
        nobodys.MarkAsTest();
        Assert.IsFalse(await _sut.IsAvailableFor(nobodys, CancellationToken.None));
        var unconfirmed = User.RegisterCustomer("prueba@example.com", "Sin confirmar", "hash", null, "ES", "es", "2026-12", DateTime.UtcNow);
        Assert.IsFalse(_sut.IsTestAccount(unconfirmed));
        Assert.ThrowsException<ArgumentNullException>(() => _sut.IsTestAccount(null!));
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => _sut.IsAvailableFor(null!, CancellationToken.None));
    }

    [TestMethod]
    public async Task WithTheGatewayAvailableEveryonePays()
    {
        _gateway.SetupGet(gateway => gateway.IsAvailable).Returns(true);
        _users.SetupGet(users => users.UserId).Returns((Guid?)null);

        Assert.IsTrue(await _sut.IsAvailableToCurrentUser(CancellationToken.None));
        Assert.IsTrue(await _sut.IsAvailableFor(OrderEmailSamples.Order(), CancellationToken.None));
    }

    private static User Customer(string email)
    {
        var user = User.RegisterCustomer(email, "Cliente", "hash", null, "ES", "es", "2026-12", DateTime.UtcNow);
        user.MarkEmailConfirmed();
        return user;
    }

    private void SignIn(User user)
    {
        _users.SetupGet(users => users.UserId).Returns(user.Id);
        _accounts.Setup(accounts => accounts.GetById(user.Id, CancellationToken.None)).ReturnsAsync(user);
    }
}
