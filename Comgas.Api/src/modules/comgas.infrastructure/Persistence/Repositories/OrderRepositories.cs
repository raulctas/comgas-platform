using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.Domain.Cylinders;
using Comgas.Domain.Orders;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Infrastructure.Persistence.Repositories;

public sealed class OrderRepository(ComgasDbContext context) : EfRepository<Order>(context), IOrderRepository
{
    protected override IQueryable<Order> Query => Set.Include(order => order.Lines).Include(order => order.Events).AsSplitQuery();

    public Task<Order?> FindByReservationCode(ReservationCode reservationCode, CancellationToken cancellationToken) =>
        Query.FirstOrDefaultAsync(order => order.ReservationCode == reservationCode, cancellationToken);

    public Task<Order?> FindByIdempotencyKey(Guid idempotencyKey, CancellationToken cancellationToken) =>
        Query.FirstOrDefaultAsync(order => order.IdempotencyKey == idempotencyKey, cancellationToken);

    public async Task<IReadOnlyList<Order>> GetPlacedBefore(DateTime createdBefore, int maxCount, CancellationToken cancellationToken) =>
        await Query.Where(order => order.Status == OrderStatus.Placed && order.CreatedAt < createdBefore)
            .OrderBy(order => order.CreatedAt)
            .Take(maxCount)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Order>> GetNotCollectedDue(DateTime now, int maxCount, CancellationToken cancellationToken) =>
        await Query.Where(order => order.NotCollectedAt == null && order.PickupFollowUpAt <= now &&
                (order.Status == OrderStatus.Paid || order.Status == OrderStatus.InWarehouse || order.Status == OrderStatus.ReadyForPickup))
            .OrderBy(order => order.PickupFollowUpAt)
            .Take(maxCount)
            .ToListAsync(cancellationToken);

    public Task<bool> ReservationCodeExists(ReservationCode reservationCode, CancellationToken cancellationToken) =>
        Set.IgnoreQueryFilters().AnyAsync(order => order.ReservationCode == reservationCode, cancellationToken);
}

public sealed class CylinderRepository(ComgasDbContext context) : EfRepository<Cylinder>(context), ICylinderRepository
{
    public Task<int> CountHeldBy(Guid contractId, CancellationToken cancellationToken) =>
        Set.CountAsync(cylinder => cylinder.ContractId == contractId, cancellationToken);

    public Task<Cylinder?> FindBySerialNumber(string serialNumber, CancellationToken cancellationToken) =>
        Set.FirstOrDefaultAsync(cylinder => cylinder.SerialNumber == serialNumber, cancellationToken);
}
