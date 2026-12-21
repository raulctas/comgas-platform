using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Orders;
using Comgas.Domain.Contracts;
using Comgas.Domain.Locations;
using Comgas.Domain.Orders;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Infrastructure.Persistence.Repositories;

/// <summary>«Mis pedidos»: los pedidos de una cuenta, filtrados y paginados en la base de datos.</summary>
public sealed class CustomerOrderReadRepository(ComgasDbContext context) : ICustomerOrderReadRepository
{
    public async Task<OrderSummaryPageDto> GetPage(Guid userId, GetOrdersByCustomerQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var rows =
            from order in context.Set<Order>().AsNoTracking()
            join contract in context.Set<Contract>().AsNoTracking() on order.ContractId equals contract.Id
            join municipality in context.Set<Municipality>().AsNoTracking() on contract.MunicipalityId equals municipality.Id
            where order.CustomerUserId == userId
            select new { Order = order, contract.Number, MunicipalityName = municipality.Name };

        if (query.Status is { } status)
        {
            rows = rows.Where(row => row.Order.Status == status);
        }

        var totalCount = await rows.CountAsync(cancellationToken);
        var page = await rows
            .OrderByDescending(row => row.Order.CreatedAt)
            .Skip(query.PageIndex * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        var orderIds = page.Select(row => row.Order.Id).ToList();
        var quantities = await context.Set<OrderLine>().AsNoTracking()
            .Where(line => orderIds.Contains(line.OrderId))
            .GroupBy(line => line.OrderId)
            .Select(group => new { OrderId = group.Key, Quantity = group.Sum(line => line.ItemsQuantity) })
            .ToDictionaryAsync(item => item.OrderId, item => item.Quantity, cancellationToken);

        var items = page.Select(row => new OrderSummaryDto(
            row.Order.ReservationCode.Value,
            row.Order.CreatedAt,
            row.Order.Status,
            row.Number.Value,
            row.MunicipalityName,
            new MoneyDto(row.Order.Total.Amount, row.Order.Total.CurrencyId),
            quantities.GetValueOrDefault(row.Order.Id))).ToList();
        return new OrderSummaryPageDto(query.PageIndex, totalCount, (totalCount + query.PageSize - 1) / query.PageSize, items);
    }
}
