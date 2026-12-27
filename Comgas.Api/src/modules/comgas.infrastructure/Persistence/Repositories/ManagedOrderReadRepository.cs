using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Orders.Management;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Contracts;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;
using Comgas.Domain.PickupPoints;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Infrastructure.Persistence.Repositories;

/// <summary>Listado de pedidos del panel: filtra, ordena y pagina en la base de datos.</summary>
public sealed class ManagedOrderReadRepository(ComgasDbContext context, IDateTimeProvider clock) : IManagedOrderReadRepository
{
    public async Task<PageDto<ManagedOrderSummaryDto>> GetPage(GetOrdersByFiltersQuery filter, IReadOnlyCollection<Guid>? pickupPointLimit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var now = clock.UtcNow;
        var rows =
            from order in Visible(pickupPointLimit)
            join contract in context.Set<Contract>().AsNoTracking() on order.ContractId equals contract.Id
            join point in context.Set<PickupPoint>().AsNoTracking() on order.PickupPointId equals point.Id
            select new { Order = order, contract.Number, PointName = point.Name };

        if (filter.Statuses is { Count: > 0 } statuses)
        {
            rows = rows.Where(row => statuses.Contains(row.Order.Status));
        }

        if (filter.PickupPointId is { } pickupPointId)
        {
            rows = rows.Where(row => row.Order.PickupPointId == pickupPointId);
        }

        if (filter.IsNotCollected is { } isNotCollected)
        {
            rows = rows.Where(row => (row.Order.NotCollectedAt != null) == isNotCollected);
        }

        if (filter.IsDelayed is { } isDelayed)
        {
            var delayed = Delayed(now).Select(order => order.Id);
            rows = rows.Where(row => delayed.Contains(row.Order.Id) == isDelayed);
        }

        if (filter.IsRefundPending is { } isRefundPending)
        {
            var pending = PendingRefunds().Select(charge => charge.OrderId);
            rows = rows.Where(row => pending.Contains(row.Order.Id) == isRefundPending);
        }

        var search = filter.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var code = ReservationCode.TryParse(search, out var parsedCode) ? parsedCode : null;
            var number = ContractNumber.TryParse(search, out var parsedNumber) ? parsedNumber : null;
            rows = rows.Where(row =>
                row.Order.ReservationCode == code
                || row.Number == number
                || row.Order.Holder.FullName.Contains(search)
                || row.Order.Pickup.FullName.Contains(search)
                || row.Order.Pickup.Phone.Contains(search)
                || row.Order.MessengerFullName!.Contains(search)
                || row.Order.MessengerPhone!.Contains(search));
        }

        rows = (filter.SortBy, filter.SortDirection) switch
        {
            (ManagedOrderSort.PaidAt, SortDirection.Asc) => rows.OrderBy(row => row.Order.PaidAt).ThenBy(row => row.Order.CreatedAt),
            (ManagedOrderSort.PaidAt, _) => rows.OrderByDescending(row => row.Order.PaidAt).ThenByDescending(row => row.Order.CreatedAt),
            (_, SortDirection.Asc) => rows.OrderBy(row => row.Order.CreatedAt),
            _ => rows.OrderByDescending(row => row.Order.CreatedAt),
        };

        var totalCount = await rows.CountAsync(cancellationToken);
        var page = await rows.Skip(filter.PageIndex * filter.PageSize).Take(filter.PageSize).ToListAsync(cancellationToken);
        var orderIds = page.Select(row => row.Order.Id).ToList();
        var lines = await context.Set<OrderLine>().AsNoTracking()
            .Where(line => orderIds.Contains(line.OrderId))
            .Select(line => new { line.OrderId, line.ProductName, line.ItemsQuantity })
            .ToListAsync(cancellationToken);

        var events = await context.Set<OrderEvent>().AsNoTracking()
            .Where(item => orderIds.Contains(item.OrderId) && (item.Type == OrderEventType.StatusChanged || item.Type == OrderEventType.ContactAttempt))
            .Select(item => new { item.OrderId, item.Type, item.StatusTo, item.EventData, item.CreatedAt })
            .ToListAsync(cancellationToken);

        var refunds = await PendingRefunds()
            .Where(charge => orderIds.Contains(charge.OrderId))
            .GroupBy(charge => charge.OrderId)
            .Select(group => new { OrderId = group.Key, Amount = group.Sum(charge => charge.Amount.Amount - charge.RefundedAmount) })
            .ToDictionaryAsync(item => item.OrderId, item => item.Amount, cancellationToken);

        DateTime Since(Order order) => events.Where(item => item.OrderId == order.Id && item.StatusTo == order.Status).Max(item => item.CreatedAt);

        LastContactDto? LastContact(Order order)
        {
            var last = events.Where(item => item.OrderId == order.Id && item.Type == OrderEventType.ContactAttempt).MaxBy(item => item.CreatedAt);
            return last is null ? null : new LastContactDto(last.CreatedAt, ContactAttempt.Parse(last.EventData!).Result);
        }

        var items = page.Select(row => new ManagedOrderSummaryDto(
            row.Order.ReservationCode.Value,
            row.Order.Status,
            row.Order.CreatedAt,
            row.Order.PaidAt,
            row.Order.PickupAvailableFrom,
            row.Number.Value,
            row.Order.Holder.FullName,
            row.Order.Pickup.FullName,
            row.Order.Pickup.Phone,
            row.PointName,
            string.Join(", ", lines.Where(line => line.OrderId == row.Order.Id).Select(line => $"{line.ItemsQuantity} × {line.ProductName}")),
            new MoneyDto(row.Order.Total.Amount, row.Order.Total.CurrencyId),
            row.Order.NotCollectedAt is not null,
            Order.IsDelayed(row.Order.Status, Since(row.Order), now),
            Since(row.Order),
            LastContact(row.Order),
            refunds.TryGetValue(row.Order.Id, out var refund) ? new MoneyDto(refund, row.Order.Total.CurrencyId) : null,
            row.Order.AllowedStatuses,
            row.Order.IsTest,
            row.Order.RowVersion)).ToList();
        return new PageDto<ManagedOrderSummaryDto>(filter.PageIndex, filter.PageSize, totalCount, items);
    }

    public async Task<IReadOnlyList<OrderStatusCountDto>> GetStatusCounts(IReadOnlyCollection<Guid>? pickupPointLimit, CancellationToken cancellationToken)
    {
        var visible = Visible(pickupPointLimit).Where(order => !order.IsTest);
        var counts = await visible
            .GroupBy(order => order.Status)
            .OrderBy(group => group.Key)
            .Select(group => new { Status = group.Key, Orders = group.Count(), NotCollected = group.Count(order => order.NotCollectedAt != null) })
            .ToListAsync(cancellationToken);
        var delayed = await Delayed(clock.UtcNow)
            .Where(order => visible.Any(item => item.Id == order.Id))
            .GroupBy(order => order.Status)
            .Select(group => new { Status = group.Key, Orders = group.Count() })
            .ToDictionaryAsync(item => item.Status, item => item.Orders, cancellationToken);
        var refundPending = await PendingRefunds()
            .Where(charge => visible.Any(order => order.Id == charge.OrderId))
            .Select(charge => charge.OrderId).Distinct().CountAsync(cancellationToken);
        return
        [
            .. counts.Select(item => new OrderStatusCountDto(
                item.Status,
                item.Orders,
                item.NotCollected,
                delayed.GetValueOrDefault(item.Status),
                item.Status == OrderStatus.Cancelled ? refundPending : 0)),
        ];
    }

    public async Task<IReadOnlyList<OrderPickupPointDto>> GetPickupPoints(IReadOnlyCollection<Guid>? pickupPointLimit, CancellationToken cancellationToken)
    {
        var points = context.Set<PickupPoint>().AsNoTracking();
        points = pickupPointLimit is null
            ? points.Where(point => context.Set<Order>().Any(order => order.PickupPointId == point.Id))
            : points.Where(point => pickupPointLimit.Contains(point.Id));
        return await points
            .OrderBy(point => point.Name)
            .Select(point => new OrderPickupPointDto(point.Id, point.Name))
            .ToListAsync(cancellationToken);
    }

    private IQueryable<Order> Visible(IReadOnlyCollection<Guid>? pickupPointLimit) =>
        pickupPointLimit is null
            ? context.Set<Order>().AsNoTracking()
            : context.Set<Order>().AsNoTracking().Where(order => pickupPointLimit.Contains(order.PickupPointId));

    /// <summary>Los cobros de pedidos cancelados a los que les queda algo por devolver.</summary>
    private IQueryable<Payment> PendingRefunds() =>
        context.Set<Payment>().AsNoTracking()
            .Where(charge => charge.Kind == PaymentKind.Payment
                && charge.Status == PaymentStatus.Succeeded
                && charge.RefundedAmount < charge.Amount.Amount
                && context.Set<Order>().Any(order => order.Id == charge.OrderId && order.Status == OrderStatus.Cancelled));

    /// <summary>Los atascados: la misma regla que Order.IsDelayed, en la base de datos.</summary>
    private IQueryable<Order> Delayed(DateTime now)
    {
        var limit = now - Order.DelayedAfter;
        return context.Set<Order>().AsNoTracking()
            .Where(order => (order.Status == OrderStatus.Paid || order.Status == OrderStatus.InWarehouse)
                && !order.Events.Any(item => item.StatusTo == order.Status && item.CreatedAt >= limit));
    }
}
