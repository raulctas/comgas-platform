using Comgas.BuildingBlocks.Domain.Persistence;

namespace Comgas.Domain.Orders;

public interface IOrderRepository : IRepository<Order>
{
    Task<Order?> FindByReservationCode(ReservationCode reservationCode, CancellationToken cancellationToken);

    Task<Order?> FindByIdempotencyKey(Guid idempotencyKey, CancellationToken cancellationToken);

    Task<bool> ReservationCodeExists(ReservationCode reservationCode, CancellationToken cancellationToken);
}
