using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain;
using Comgas.Domain.Orders;

namespace Comgas.Application.Business.Orders;

/// <summary>
/// Acceso del pagador a su pedido: el token del enlace de seguimiento o la cuenta con la que compró. Si no cuadra, 404
/// (no se revela que el pedido existe).
/// </summary>
public static class OrderAccess
{
    public static async Task<Order> Find(IOrderRepository orders, IUserContextProvider users, string reservationCode, string? accessToken, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(users);
        var order = ReservationCode.TryParse(reservationCode, out var code)
            ? await orders.FindByReservationCode(code, cancellationToken)
            : null;
        var allowed = order is not null &&
            (order.AcceptsAccessToken(accessToken) || (users.UserId is not null && order.CustomerUserId == users.UserId));
        return allowed ? order! : throw new NotFoundException("Order", reservationCode, ComgasErrors.OrderAccessDenied);
    }
}
