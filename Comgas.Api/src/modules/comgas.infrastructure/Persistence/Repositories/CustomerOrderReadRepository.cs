using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Orders;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.Domain.Orders;
using Comgas.Domain.PickupPoints;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Infrastructure.Persistence.Repositories;

/// <summary>«Mis pedidos»: los pedidos de una cuenta, filtrados y paginados en la base de datos.</summary>
public sealed class CustomerOrderReadRepository(ComgasDbContext context) : ICustomerOrderReadRepository
{
    public async Task<PageDto<OrderSummaryDto>> GetPage(Guid userId, GetOrdersByCustomerQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var rows =
            from order in context.Set<Order>().AsNoTracking()
            join point in context.Set<PickupPoint>().AsNoTracking() on order.PickupPointId equals point.Id
            where order.CustomerUserId == userId
            select new { Order = order, PointName = point.Name };

        if (query.Status is { } status)
        {
            rows = rows.Where(row => row.Order.Status == status);
        }

        if (query.IsClosed is { } isClosed)
        {
            rows = rows.Where(row => PeopleReadRepository.ClosedStatuses.Contains(row.Order.Status) == isClosed);
        }

        var totalCount = await rows.CountAsync(cancellationToken);
        var sorted = query.OldestFirst
            ? rows.OrderBy(row => row.Order.CreatedAt).ThenBy(row => row.Order.Id)
            : rows.OrderByDescending(row => row.Order.CreatedAt).ThenByDescending(row => row.Order.Id);
        var page = await sorted
            .Skip(query.PageIndex * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        var orderIds = page.Select(row => row.Order.Id).ToList();
        var lines = (await context.Set<OrderLine>().AsNoTracking()
            .Where(line => orderIds.Contains(line.OrderId))
            .Select(line => new { line.OrderId, line.ProductName, line.ProductNameEnglish, line.ItemsQuantity })
            .ToListAsync(cancellationToken))
            .ToLookup(line => line.OrderId, line => new OrderSummaryLineDto(new LocalizedTextDto(line.ProductName, line.ProductNameEnglish), line.ItemsQuantity));

        var items = page.Select(row => new OrderSummaryDto(
            row.Order.ReservationCode.Value,
            row.Order.CreatedAt,
            row.Order.Status,
            row.PointName,
            row.Order.Pickup.FullName,
            new MoneyDto(row.Order.Total.Amount, row.Order.Total.CurrencyId),
            lines[row.Order.Id].Sum(line => line.ItemsQuantity),
            [.. lines[row.Order.Id]])).ToList();
        return new PageDto<OrderSummaryDto>(query.PageIndex, query.PageSize, totalCount, items);
    }
}
