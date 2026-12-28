using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Sales;
using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.Domain.Common;
using Comgas.Domain.Locations;
using Comgas.Domain.Orders;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;
using Comgas.Domain.Sales;
using Comgas.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Infrastructure.Persistence.Repositories;

public sealed class SalesQuotaRepository(ComgasDbContext context) : EfRepository<SalesQuota>(context), ISalesQuotaRepository
{
    public Task<SalesQuota?> FindBy(Guid pickupPointId, Guid productId, CancellationToken cancellationToken) =>
        Of(pickupPointId, productId).FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> TryTake(Guid pickupPointId, Guid productId, int quantity, CancellationToken cancellationToken) =>
        await Of(pickupPointId, productId).Where(quota => quota.AvailableQuantity >= quantity)
            .ExecuteUpdateAsync(
                quota => quota
                    .SetProperty(item => item.AvailableQuantity, item => item.AvailableQuantity - quantity)
                    .SetProperty(item => item.RowVersion, item => item.RowVersion + 1),
                cancellationToken) > 0;

    public Task GiveBack(Guid pickupPointId, Guid productId, int quantity, CancellationToken cancellationToken) =>
        Of(pickupPointId, productId).ExecuteUpdateAsync(
            quota => quota
                .SetProperty(item => item.AvailableQuantity, item => item.AvailableQuantity + quantity)
                .SetProperty(item => item.RowVersion, item => item.RowVersion + 1),
            cancellationToken);

    private IQueryable<SalesQuota> Of(Guid pickupPointId, Guid productId) =>
        Set.Where(quota => quota.PickupPointId == pickupPointId && quota.ProductId == productId);
}

/// <summary>Cupos y ventas por punto para la dirección, sin seguimiento de cambios.</summary>
public sealed class SalesReadRepository(ComgasDbContext context) : ISalesReadRepository
{
    public async Task<IReadOnlyList<SalesQuotaDto>> GetQuotas(DateOnly today, CancellationToken cancellationToken)
    {
        var rows = await (
            from offered in context.Set<PickupPointProduct>().AsNoTracking()
            join point in context.Set<PickupPoint>().AsNoTracking() on offered.PickupPointId equals point.Id
            join municipality in context.Set<Municipality>().AsNoTracking() on point.MunicipalityId equals municipality.Id
            join province in context.Set<Province>().AsNoTracking() on municipality.ProvinceId equals province.Id
            join product in context.Set<Product>().AsNoTracking() on offered.ProductId equals product.Id
            where product.IsActive
            orderby point.SortOrder, point.Name, point.Id, product.SortOrder
            select new { PointId = point.Id, PointName = point.Name, ProvinceName = province.Name, IsOpen = point.IsActive && municipality.IsActive, ProductId = product.Id, product.Texts }).ToListAsync(cancellationToken);
        var quotas = await context.Set<SalesQuota>().AsNoTracking()
            .ToDictionaryAsync(quota => (quota.PickupPointId, quota.ProductId), cancellationToken);
        var sold = await QuantitiesOf(Sold(), cancellationToken);
        var awaiting = await QuantitiesOf(Real().Where(order => order.Status == OrderStatus.Placed), cancellationToken);
        return [.. rows.Select(row =>
        {
            var key = (row.PointId, row.ProductId);
            var quota = quotas.GetValueOrDefault(key);
            return new SalesQuotaDto(
                row.PointId,
                row.PointName,
                row.ProvinceName,
                row.IsOpen,
                row.ProductId,
                Name(row.Texts),
                quota?.AvailableQuantity,
                awaiting.GetValueOrDefault(key),
                sold.GetValueOrDefault(key),
                quota is { AvailableQuantity: 0 } && quota.BackOnSaleOn >= today ? quota.BackOnSaleOn : null,
                quota?.RowVersion);
        })];
    }

    public async Task<IReadOnlyList<SalesQuotaChangeDto>> GetQuotaChanges(int maxChanges, CancellationToken cancellationToken)
    {
        // Sin filtros: salen también los productos y las cuentas ya eliminados.
        var rows = await (
            from change in context.Set<SalesQuotaChange>().AsNoTracking()
            join quota in context.Set<SalesQuota>().AsNoTracking() on change.SalesQuotaId equals quota.Id
            join point in context.Set<PickupPoint>().AsNoTracking() on quota.PickupPointId equals point.Id
            join product in context.Set<Product>().AsNoTracking() on quota.ProductId equals product.Id
            join user in context.Set<User>().AsNoTracking() on change.CreatedBy equals (Guid?)user.Id into authors
            from author in authors.DefaultIfEmpty()
            orderby change.CreatedAt descending, change.Id descending
            select new { Change = change, PointName = point.Name, product.Texts, AuthorName = author!.FullName }).IgnoreQueryFilters().Take(maxChanges).ToListAsync(cancellationToken);
        return [.. rows.Select(row => new SalesQuotaChangeDto(
            row.Change.Id,
            row.PointName,
            Name(row.Texts),
            row.Change.CreatedAt,
            row.AuthorName,
            row.Change.QuantityFrom,
            row.Change.QuantityTo,
            row.Change.BackOnSaleOn))];
    }

    public async Task<IReadOnlyList<PickupPointSalesDto>> GetPickupPointSales(DateTime since, DateTime until, CancellationToken cancellationToken)
    {
        var totals = await Sold(since, until).GroupBy(order => order.PickupPointId)
            .Select(group => new { PointId = group.Key, Orders = group.Count(), Amount = group.Sum(order => order.Total.Amount) })
            .ToListAsync(cancellationToken);
        var ids = totals.Select(total => total.PointId).ToList();
        var points = await (
            from point in context.Set<PickupPoint>().AsNoTracking().IgnoreQueryFilters()
            join municipality in context.Set<Municipality>().AsNoTracking() on point.MunicipalityId equals municipality.Id
            join province in context.Set<Province>().AsNoTracking() on municipality.ProvinceId equals province.Id
            where ids.Contains(point.Id)
            select new { point.Id, point.Name, ProvinceName = province.Name }).ToDictionaryAsync(point => point.Id, cancellationToken);
        var quantities = await QuantitiesOf(Sold(since, until), cancellationToken);
        var products = await context.Set<Product>().AsNoTracking().IgnoreQueryFilters()
            .OrderBy(product => product.SortOrder)
            .Select(product => new { product.Id, product.Texts })
            .ToListAsync(cancellationToken);
        return [.. totals.OrderByDescending(total => total.Amount).ThenBy(total => points[total.PointId].Name, StringComparer.Ordinal)
            .Select(total => new PickupPointSalesDto(
                total.PointId,
                points[total.PointId].Name,
                points[total.PointId].ProvinceName,
                total.Orders,
                new MoneyDto(total.Amount, Money.Dollars(0).CurrencyId),
                [.. products.Where(product => quantities.ContainsKey((total.PointId, product.Id)))
                    .Select(product => new ProductSalesDto(product.Id, Name(product.Texts), quantities[(total.PointId, product.Id)]))]))];
    }

    public async Task<HourlySales> GetHourlySales(DateTime since, DateTime until, Guid? pickupPointId, CancellationToken cancellationToken)
    {
        var sold = Sold(since, until).Where(order => pickupPointId == null || order.PickupPointId == pickupPointId);
        var orders = await sold
            .GroupBy(order => new { order.PaidAt!.Value.Date, order.PaidAt!.Value.Hour })
            .Select(group => new { group.Key.Date, group.Key.Hour, Orders = group.Count(), Amount = group.Sum(order => order.Total.Amount) })
            .ToListAsync(cancellationToken);
        var units = await sold
            .Join(context.Set<OrderLine>(), order => order.Id, line => line.OrderId, (order, line) => new { PaidAt = order.PaidAt!.Value, line.ProductId, line.ItemsQuantity })
            .GroupBy(line => new { line.PaidAt.Date, line.PaidAt.Hour, line.ProductId })
            .Select(group => new { group.Key.Date, group.Key.Hour, group.Key.ProductId, Quantity = group.Sum(line => line.ItemsQuantity) })
            .ToListAsync(cancellationToken);
        var names = await context.Set<Product>().AsNoTracking().IgnoreQueryFilters()
            .Select(product => new { product.Id, product.Texts })
            .ToDictionaryAsync(product => product.Id, product => Name(product.Texts), cancellationToken);
        return new HourlySales(
            [.. orders.Select(item => new HourlyOrders(Utc(item.Date, item.Hour), item.Orders, item.Amount))],
            [.. units.Select(item => new HourlyUnits(Utc(item.Date, item.Hour), item.ProductId, item.Quantity))],
            names);
    }

    private static DateTime Utc(DateTime date, int hour) => DateTime.SpecifyKind(date.AddHours(hour), DateTimeKind.Utc);

    private IQueryable<Order> Real() => context.Set<Order>().AsNoTracking().Where(order => !order.IsTest);

    /// <summary>Pagado y sin cancelar.</summary>
    private IQueryable<Order> Sold() => Real().Where(order => order.PaidAt != null && order.CancelledAt == null);

    /// <summary>Lo pagado entre esas horas, la última sin incluir.</summary>
    private IQueryable<Order> Sold(DateTime since, DateTime until) => Sold().Where(order => order.PaidAt >= since && order.PaidAt < until);

    private Task<Dictionary<(Guid PickupPointId, Guid ProductId), int>> QuantitiesOf(IQueryable<Order> orders, CancellationToken cancellationToken) =>
        orders.Join(context.Set<OrderLine>(), order => order.Id, line => line.OrderId, (order, line) => new { order.PickupPointId, line.ProductId, line.ItemsQuantity })
            .GroupBy(line => new { line.PickupPointId, line.ProductId })
            .Select(group => new { group.Key.PickupPointId, group.Key.ProductId, Quantity = group.Sum(line => line.ItemsQuantity) })
            .ToDictionaryAsync(item => (item.PickupPointId, item.ProductId), item => item.Quantity, cancellationToken);

    private static LocalizedTextDto Name(ProductTexts texts) => new(texts.Name, texts.NameEnglish);
}
