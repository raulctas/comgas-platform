using Comgas.BuildingBlocks.Domain.Persistence;

namespace Comgas.Domain.Orders;

public interface IOrderRepository : IRepository<Order>
{
    Task<Order?> FindByReservationCode(ReservationCode reservationCode, CancellationToken cancellationToken);

    Task<Order?> FindByIdempotencyKey(Guid idempotencyKey, CancellationToken cancellationToken);

    /// <summary>Los que llevan listos desde esa hora o antes y no están marcados "Sin recoger", primero los más antiguos.</summary>
    Task<IReadOnlyList<Order>> GetUncollected(DateTime availableBefore, int maxCount, CancellationToken cancellationToken);

    /// <summary>
    /// Los que esperan el pago desde esa hora o antes, primero los más antiguos. Deja fuera los que tienen un pago empezado
    /// después de <paramref name="paymentStartedAfter"/> y sin terminar: puede que se estén pagando ahora mismo.
    /// </summary>
    Task<IReadOnlyList<Order>> GetUnpaid(DateTime placedBefore, DateTime paymentStartedAfter, int maxCount, CancellationToken cancellationToken);

    Task<bool> ReservationCodeExists(ReservationCode reservationCode, CancellationToken cancellationToken);
}
