using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Orders.Management;
using Comgas.Domain.Contracts;
using Comgas.Domain.Orders;
using Comgas.Domain.PickupPoints;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Infrastructure.Persistence.Repositories;

/// <summary>Listado de pedidos del panel: filtra, ordena y pagina en la base de datos.</summary>
public sealed class ManagedOrderReadRepository(ComgasDbContext context) : IManagedOrderReadRepository
{
    public async Task<ManagedOrderSummaryPageDto> GetPage(GetOrdersByFiltersQuery filter, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var rows =
            from order in context.Set<Order>().AsNoTracking()
            join contract in context.Set<Contract>().AsNoTracking() on order.ContractId equals contract.Id
            join point in context.Set<PickupPoint>().AsNoTracking() on order.PickupPointId equals point.Id
            select new { Order = order, contract.Number, contract.Segment, PointName = point.Name };

        if (filter.Statuses is { Count: > 0 } statuses)
        {
            rows = rows.Where(row => statuses.Contains(row.Order.Status));
        }

        if (filter.IsNotCollected is { } isNotCollected)
        {
            rows = rows.Where(row => (row.Order.NotCollectedAt != null) == isNotCollected);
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
                || row.Order.Holder.Phone.Contains(search));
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

        var items = page.Select(row => new ManagedOrderSummaryDto(
            row.Order.ReservationCode.Value,
            row.Order.Status,
            row.Order.CreatedAt,
            row.Order.PaidAt,
            row.Order.PickupAvailableFrom,
            row.Number.Value,
            row.Segment,
            row.Order.Holder.FullName,
            row.Order.Holder.Phone,
            row.PointName,
            string.Join(", ", lines.Where(line => line.OrderId == row.Order.Id).Select(line => $"{line.ItemsQuantity} × {line.ProductName}")),
            new MoneyDto(row.Order.Total.Amount, row.Order.Total.CurrencyId),
            row.Order.NotCollectedAt is not null,
            row.Order.AllowedStatuses,
            row.Order.RowVersion)).ToList();
        return new ManagedOrderSummaryPageDto(filter.PageIndex, totalCount, (totalCount + filter.PageSize - 1) / filter.PageSize, items);
    }

    public async Task<IReadOnlyList<OrderStatusCountDto>> GetStatusCounts(CancellationToken cancellationToken) =>
        await context.Set<Order>().AsNoTracking()
            .GroupBy(order => order.Status)
            .OrderBy(group => group.Key)
            .Select(group => new OrderStatusCountDto(group.Key, group.Count(), group.Count(order => order.NotCollectedAt != null)))
            .ToListAsync(cancellationToken);
}
