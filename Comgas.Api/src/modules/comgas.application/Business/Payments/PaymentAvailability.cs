using Comgas.BuildingBlocks.Application.Users;
using Comgas.Domain.Orders;
using Comgas.Domain.Users;

namespace Comgas.Application.Business.Payments;

/// <summary>
/// Quién puede pagar. Con la pasarela disponible, todos. Si solo hay una cuenta de prueba, únicamente esa, con su sesión
/// abierta y para los pedidos que hizo como prueba: así se ensaya la compra en producción sin que nadie más se lleve un
/// pedido sin pagarlo.
/// </summary>
public sealed class PaymentAvailability(IPaymentGateway gateway, IUserRepository accounts, IUserContextProvider users)
{
    /// <summary>Si los pedidos de esta cuenta son de prueba.</summary>
    public bool IsTestAccount(User account)
    {
        ArgumentNullException.ThrowIfNull(account);
        return gateway.TestAccountEmail is { } email && account.IsEmailConfirmed && account.Email == User.NormalizeEmail(email);
    }

    public async Task<bool> IsAvailableToCurrentUser(CancellationToken cancellationToken) =>
        gateway.IsAvailable
        || (gateway.TestAccountEmail is not null && users.UserId is { } userId && IsTestAccount(await accounts.GetById(userId, cancellationToken)));

    public async Task<bool> IsAvailableFor(Order order, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(order);
        return gateway.IsAvailable
            || (order.IsTest && order.CustomerUserId == users.UserId && await IsAvailableToCurrentUser(cancellationToken));
    }
}
