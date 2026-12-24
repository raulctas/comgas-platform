using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.Domain.Cylinders;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Infrastructure.Persistence.Repositories;

public sealed class OrderRepository(ComgasDbContext context) : EfRepository<Order>(context), IOrderRepository
{
    private readonly DbSet<Payment> _payments = context.Set<Payment>();

    protected override IQueryable<Order> Query => Set.Include(order => order.Lines).Include(order => order.Events).Include(order => order.DeliveryCylinders).AsSplitQuery();

    public Task<Order?> FindByReservationCode(ReservationCode reservationCode, CancellationToken cancellationToken) =>
        Query.FirstOrDefaultAsync(order => order.ReservationCode == reservationCode, cancellationToken);

    public Task<Order?> FindByIdempotencyKey(Guid idempotencyKey, CancellationToken cancellationToken) =>
        Query.FirstOrDefaultAsync(order => order.IdempotencyKey == idempotencyKey, cancellationToken);

    public async Task<IReadOnlyList<Order>> GetUncollected(DateTime availableBefore, int maxCount, CancellationToken cancellationToken) =>
        await Query
            .Where(order => order.Status == OrderStatus.ReadyForPickup && order.NotCollectedAt == null && order.PickupAvailableFrom <= availableBefore)
            .OrderBy(order => order.PickupAvailableFrom)
            .Take(maxCount)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Order>> GetUnpaid(DateTime placedBefore, DateTime paymentStartedAfter, int maxCount, CancellationToken cancellationToken)
    {
        var inProgress = _payments.Where(payment => payment.Status == PaymentStatus.Pending && payment.CreatedAt > paymentStartedAfter);
        return await Query
            .Where(order => order.Status == OrderStatus.Placed && order.CreatedAt <= placedBefore && !inProgress.Any(payment => payment.OrderId == order.Id))
            .OrderBy(order => order.CreatedAt)
            .Take(maxCount)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ReservationCodeExists(ReservationCode reservationCode, CancellationToken cancellationToken) =>
        Set.IgnoreQueryFilters().AnyAsync(order => order.ReservationCode == reservationCode, cancellationToken);
}

public sealed class CylinderRepository(ComgasDbContext context) : EfRepository<Cylinder>(context), ICylinderRepository
{
    public Task<int> CountHeldBy(Guid contractId, CancellationToken cancellationToken) =>
        Set.CountAsync(cylinder => cylinder.ContractId == contractId, cancellationToken);

    public async Task<IReadOnlyList<Cylinder>> GetHeldBy(Guid contractId, CancellationToken cancellationToken) =>
        await Set.Where(cylinder => cylinder.ContractId == contractId).OrderBy(cylinder => cylinder.SerialNumber).ToListAsync(cancellationToken);

    public Task<Cylinder?> FindBySerialNumber(string serialNumber, CancellationToken cancellationToken) =>
        Set.FirstOrDefaultAsync(cylinder => cylinder.SerialNumber == serialNumber, cancellationToken);
}
