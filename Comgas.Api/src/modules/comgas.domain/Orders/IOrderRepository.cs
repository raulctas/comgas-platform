using Comgas.BuildingBlocks.Domain.Persistence;

namespace Comgas.Domain.Orders;

public interface IOrderRepository : IRepository<Order>
{
    Task<Order?> FindByReservationCode(ReservationCode reservationCode, CancellationToken cancellationToken);

    Task<Order?> FindByIdempotencyKey(Guid idempotencyKey, CancellationToken cancellationToken);

    /// <summary>Pedidos en Placed creados antes de una fecha (sin pagar a tiempo).</summary>
    Task<IReadOnlyList<Order>> GetPlacedBefore(DateTime createdBefore, int maxCount, CancellationToken cancellationToken);

    /// <summary>Pedidos pagados sin entregar cuyo seguimiento ya tocó y aún no están marcados "Sin recoger".</summary>
    Task<IReadOnlyList<Order>> GetNotCollectedDue(DateTime now, int maxCount, CancellationToken cancellationToken);

    Task<bool> ReservationCodeExists(ReservationCode reservationCode, CancellationToken cancellationToken);
}
