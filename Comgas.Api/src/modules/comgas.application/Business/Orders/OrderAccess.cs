using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain.Orders;

namespace Comgas.Application.Business.Orders;

/// <summary>
/// Busca un pedido para quien lo compró, con su sesión o con el token de acceso del pedido. Uno ajeno responde 404, igual
/// que uno que no existe.
/// </summary>
public sealed class OrderAccess(IOrderRepository orders, IUserContextProvider users)
{
    public async Task<Order> Find(string reservationCode, string? accessToken, CancellationToken cancellationToken)
    {
        var order = ReservationCode.TryParse(reservationCode, out var code)
            ? await orders.FindByReservationCode(code, cancellationToken)
            : null;
        var isOwner = order?.CustomerUserId is { } owner && owner == users.UserId;
        return order is not null && (isOwner || order.AcceptsAccessToken(accessToken))
            ? order
            : throw new NotFoundException("Order", reservationCode);
    }
}
