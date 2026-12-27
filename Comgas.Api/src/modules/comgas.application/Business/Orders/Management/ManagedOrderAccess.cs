using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain;
using Comgas.Domain.Orders;
using Comgas.Domain.Users;

namespace Comgas.Application.Business.Orders.Management;

/// <summary>
/// Qué pedidos ve quien usa el panel: un gestor, solo los de sus puntos de entrega (ninguno si no tiene); los demás,
/// todos. Todo lo que lee o cambia un pedido desde el panel pasa por aquí. Se mira el punto en cada petición, para que un
/// cambio valga al momento.
/// </summary>
public sealed class ManagedOrderAccess(IOrderRepository orders, IUserRepository users, IUserContextProvider currentUser)
{
    /// <summary>Los puntos que ve; null si los ve todos.</summary>
    public async Task<IReadOnlyCollection<Guid>?> GetPickupPointLimit(CancellationToken cancellationToken) =>
        currentUser.Role == UserRole.Manager
            ? (await users.GetById(currentUser.GetRequiredUserId(), cancellationToken)).PickupPointIds
            : null;

    /// <summary>NotFoundException si no existe o es de otro punto.</summary>
    public async Task<Order> Get(string? reservationCode, CancellationToken cancellationToken)
    {
        var order = ReservationCode.TryParse(reservationCode, out var code) ? await orders.FindByReservationCode(code, cancellationToken) : null;
        var limit = await GetPickupPointLimit(cancellationToken);
        if (order is null || (limit is not null && !limit.Contains(order.PickupPointId)))
        {
            throw new NotFoundException(nameof(Order), reservationCode ?? string.Empty);
        }

        return order;
    }

    /// <summary>El pedido, si sigue como estaba en la ficha; 409 (ConcurrentUpdate) si cambió después.</summary>
    public async Task<Order> GetVersion(string? reservationCode, int? rowVersion, CancellationToken cancellationToken)
    {
        var order = await Get(reservationCode, cancellationToken);
        return order.RowVersion == rowVersion ? order : throw new ConcurrentUpdateException(nameof(Order), order.ReservationCode.Value);
    }

    /// <summary>Con el código ya comprobado se puede decir la verdad: se recoge en otro punto.</summary>
    public async Task EnsureIsAtOwnPoint(Order order, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(order);
        if (await GetPickupPointLimit(cancellationToken) is { } limit && !limit.Contains(order.PickupPointId))
        {
            throw new ConflictException(ComgasErrors.OrderAtAnotherPickupPoint, "The order is collected at another pickup point.");
        }
    }
}
