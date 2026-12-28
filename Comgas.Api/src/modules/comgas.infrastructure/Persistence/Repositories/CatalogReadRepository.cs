using System.Globalization;
using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Catalog.Management;
using Comgas.Domain.Contracts;
using Comgas.Domain.Locations;
using Comgas.Domain.Orders;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;
using Comgas.Domain.Sales;
using Comgas.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Infrastructure.Persistence.Repositories;

/// <summary>Lecturas del catálogo público con proyecciones y sin seguimiento de cambios.</summary>
public sealed class CatalogReadRepository(ComgasDbContext context) : ICatalogReadRepository
{
    public async Task<IReadOnlyList<ProductDto>> GetActiveProducts(CancellationToken cancellationToken) =>
        await ActiveProducts().OrderBy(product => product.SortOrder).ThenBy(product => product.Slug)
            .Select(product => new ProductDto(product.Id, product.Slug, new LocalizedTextDto(product.Texts.Name, product.Texts.NameEnglish), new LocalizedTextDto(product.Texts.Description, product.Texts.DescriptionEnglish), product.Type, product.WeightKilograms, new MoneyDto(product.Price.Amount, product.Price.CurrencyId)))
            .ToListAsync(cancellationToken);

    public Task<ProductDto?> FindActiveProductBySlug(string slug, CancellationToken cancellationToken) =>
        ActiveProducts().Where(product => product.Slug == slug)
            .Select(product => new ProductDto(product.Id, product.Slug, new LocalizedTextDto(product.Texts.Name, product.Texts.NameEnglish), new LocalizedTextDto(product.Texts.Description, product.Texts.DescriptionEnglish), product.Type, product.WeightKilograms, new MoneyDto(product.Price.Amount, product.Price.CurrencyId)))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<ManagedProductDto>> GetManagedProducts(CancellationToken cancellationToken) =>
        await context.Set<Product>().AsNoTracking().OrderBy(product => product.SortOrder).ThenBy(product => product.Slug)
            .Select(product => new ManagedProductDto(product.Id, product.Slug, new LocalizedTextDto(product.Texts.Name, product.Texts.NameEnglish), new LocalizedTextDto(product.Texts.Description, product.Texts.DescriptionEnglish), product.Type, new MoneyDto(product.Price.Amount, product.Price.CurrencyId), product.IsActive, product.RowVersion))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ProductChangeDto>> GetProductChanges(int maxChanges, CancellationToken cancellationToken)
    {
        // Sin filtros: salen también los productos y las cuentas ya eliminados.
        var rows = await (
            from change in context.Set<ProductChange>().AsNoTracking()
            join product in context.Set<Product>().AsNoTracking() on change.ProductId equals product.Id
            join user in context.Set<User>().AsNoTracking() on change.CreatedBy equals (Guid?)user.Id into authors
            from author in authors.DefaultIfEmpty()
            orderby change.CreatedAt descending, change.Id descending
            select new { Change = change, product.Texts, AuthorName = author!.FullName }).IgnoreQueryFilters().Take(maxChanges).ToListAsync(cancellationToken);
        return [.. rows.Select(row => new ProductChangeDto(
            row.Change.Id,
            new LocalizedTextDto(row.Texts.Name, row.Texts.NameEnglish),
            row.Change.CreatedAt,
            row.AuthorName,
            Amount(row.Change.PriceFromAmount, row.Change.CurrencyId),
            Amount(row.Change.PriceToAmount, row.Change.CurrencyId),
            row.Change.IsActiveTo))];

        static MoneyDto? Amount(decimal? amount, string? currencyId) => amount is { } value ? new MoneyDto(value, currencyId!) : null;
    }

    public async Task<IReadOnlyList<ManagedPickupPointDto>> GetManagedPickupPoints(IReadOnlyCollection<Guid>? pickupPointIds, CancellationToken cancellationToken)
    {
        var rows = await (
            from point in context.Set<PickupPoint>().AsNoTracking()
            join municipality in context.Set<Municipality>().AsNoTracking() on point.MunicipalityId equals municipality.Id
            join province in context.Set<Province>().AsNoTracking() on municipality.ProvinceId equals province.Id
            where pickupPointIds == null || pickupPointIds.Contains(point.Id)
            orderby point.SortOrder, point.Name
            select new { Point = point, MunicipalityName = municipality.Name, IsMunicipalityActive = municipality.IsActive, ProvinceName = province.Name }).ToListAsync(cancellationToken);
        var ids = rows.Select(row => row.Point.Id).ToList();
        var hours = await context.Set<PickupPointOpeningHour>().AsNoTracking().Where(day => ids.Contains(day.PickupPointId))
            .OrderBy(day => day.WeekDay).ToListAsync(cancellationToken);
        var products = await context.Set<PickupPointProduct>().AsNoTracking().Where(product => ids.Contains(product.PickupPointId)).ToListAsync(cancellationToken);
        var openOrders = await context.Set<Order>().AsNoTracking()
            .Where(order => ids.Contains(order.PickupPointId) && !PeopleReadRepository.ClosedStatuses.Contains(order.Status))
            .GroupBy(order => order.PickupPointId)
            .Select(group => new { PickupPointId = group.Key, Quantity = group.Count() })
            .ToDictionaryAsync(item => item.PickupPointId, item => item.Quantity, cancellationToken);
        return [.. rows.Select(row => new ManagedPickupPointDto(
            row.Point.Id,
            row.Point.Code,
            row.Point.Name,
            row.Point.MunicipalityId,
            row.MunicipalityName,
            row.ProvinceName,
            row.Point.Address,
            row.Point.Directions,
            row.Point.Phone,
            [.. hours.Where(day => day.PickupPointId == row.Point.Id).Select(day => new OpeningHourDto(day.WeekDay, Time(day.OpensAt), Time(day.ClosesAt)))],
            [.. products.Where(product => product.PickupPointId == row.Point.Id).Select(product => product.ProductId)],
            row.Point.IsProvisional,
            row.Point.IsActive,
            row.IsMunicipalityActive,
            openOrders.GetValueOrDefault(row.Point.Id),
            row.Point.RowVersion))];
    }

    public async Task<IReadOnlyList<ManagedMunicipalityDto>> GetManagedMunicipalities(Guid? municipalityId, CancellationToken cancellationToken) =>
        await (
            from municipality in context.Set<Municipality>().AsNoTracking()
            join province in context.Set<Province>().AsNoTracking() on municipality.ProvinceId equals province.Id
            where municipalityId == null || municipality.Id == municipalityId
            orderby province.Name, municipality.Name
            select new ManagedMunicipalityDto(
                municipality.Id,
                municipality.Name,
                province.Id,
                province.Name,
                municipality.IsActive,
                context.Set<PickupPoint>().Count(point => point.MunicipalityId == municipality.Id && point.IsActive),
                context.Set<Contract>().Count(contract => contract.MunicipalityId == municipality.Id))).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ProvinceDto>> GetProvinces(CancellationToken cancellationToken)
    {
        var covered = await CoveredMunicipalities().Select(municipality => municipality.ProvinceId).Distinct().ToListAsync(cancellationToken);
        var provinces = await context.Set<Province>().AsNoTracking().Where(province => province.IsActive)
            .OrderBy(province => province.Name)
            .Select(province => new { province.Id, province.Name })
            .ToListAsync(cancellationToken);
        return [.. provinces.Select(province => new ProvinceDto(province.Id, province.Name, covered.Contains(province.Id)))];
    }

    public Task<bool> ProvinceExists(Guid provinceId, CancellationToken cancellationToken) =>
        context.Set<Province>().AnyAsync(province => province.Id == provinceId && province.IsActive, cancellationToken);

    public async Task<IReadOnlyList<MunicipalityDto>> GetMunicipalities(Guid provinceId, CancellationToken cancellationToken) =>
        await context.Set<Municipality>().AsNoTracking().Where(municipality => municipality.ProvinceId == provinceId)
            .OrderBy(municipality => municipality.Name)
            .Select(municipality => new
            {
                municipality.Id,
                municipality.Name,
                municipality.IsActive,
                Points = context.Set<PickupPoint>().Count(point => point.MunicipalityId == municipality.Id && point.IsActive),
            })
            .Select(municipality => new MunicipalityDto(municipality.Id, municipality.Name, municipality.IsActive && municipality.Points > 0, municipality.IsActive ? municipality.Points : 0))
            .ToListAsync(cancellationToken);

    public Task<MunicipalityLocationDto?> FindMunicipalityLocation(Guid municipalityId, CancellationToken cancellationToken) =>
        context.Set<Municipality>().AsNoTracking().Where(municipality => municipality.Id == municipalityId)
            .Join(context.Set<Province>(), municipality => municipality.ProvinceId, province => province.Id, (municipality, province) =>
                new MunicipalityLocationDto(municipality.Id, municipality.Name, province.Id, province.Name))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<PickupPointDto?> FindPickupPoint(Guid pickupPointId, CancellationToken cancellationToken)
    {
        var points = await PickupPoints(
            context.Set<PickupPoint>().AsNoTracking().Where(point => point.Id == pickupPointId),
            context.Set<Municipality>().AsNoTracking(),
            null,
            null,
            null,
            DateOnly.MaxValue, // El de un pedido ya hecho: no importa cuándo vuelve lo agotado.
            cancellationToken);
        return points.Count > 0 ? points[0] : null;
    }

    public Task<IReadOnlyList<PickupPointDto>> GetActivePickupPoints(Guid? provinceId, Guid? municipalityId, Guid? productId, DateOnly today, CancellationToken cancellationToken) =>
        PickupPoints(context.Set<PickupPoint>().AsNoTracking().Where(point => point.IsActive), CoveredMunicipalities(), provinceId, municipalityId, productId, today, cancellationToken);

    private async Task<IReadOnlyList<PickupPointDto>> PickupPoints(
        IQueryable<PickupPoint> source,
        IQueryable<Municipality> municipalities,
        Guid? provinceId,
        Guid? municipalityId,
        Guid? productId,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var points = source
            .Join(municipalities, point => point.MunicipalityId, municipality => municipality.Id, (point, municipality) => new { Point = point, Municipality = municipality })
            .Join(context.Set<Province>(), item => item.Municipality.ProvinceId, province => province.Id, (item, province) => new { item.Point, item.Municipality, Province = province });
        if (provinceId is not null)
        {
            points = points.Where(item => item.Province.Id == provinceId);
        }

        if (municipalityId is not null)
        {
            points = points.Where(item => item.Municipality.Id == municipalityId);
        }

        var rows = await points.OrderBy(item => item.Point.SortOrder).ThenBy(item => item.Point.Name)
            .Select(item => new
            {
                item.Point.Id,
                item.Point.Code,
                item.Point.Name,
                item.Point.IsProvisional,
                MunicipalityName = item.Municipality.Name,
                ProvinceName = item.Province.Name,
                item.Point.Address,
                item.Point.Directions,
                item.Point.Phone,
                item.Point.Latitude,
                item.Point.Longitude,
            })
            .ToListAsync(cancellationToken);
        var ids = rows.Select(row => row.Id).ToList();
        var hours = await context.Set<PickupPointOpeningHour>().AsNoTracking().Where(day => ids.Contains(day.PickupPointId))
            .OrderBy(day => day.WeekDay).ToListAsync(cancellationToken);
        var products = await context.Set<PickupPointProduct>().AsNoTracking().Where(product => ids.Contains(product.PickupPointId))
            .Join(ActiveProducts(), offered => offered.ProductId, product => product.Id, (offered, product) => new { offered.PickupPointId, offered.ProductId, product.SortOrder })
            .OrderBy(offered => offered.SortOrder)
            .ToListAsync(cancellationToken);
        var quotas = await context.Set<SalesQuota>().AsNoTracking()
            .Where(quota => ids.Contains(quota.PickupPointId))
            .Select(quota => new { quota.PickupPointId, quota.ProductId, quota.AvailableQuantity, quota.BackOnSaleOn })
            .ToListAsync(cancellationToken);
        var onSale = quotas.Where(quota => quota.AvailableQuantity > 0).Select(quota => (quota.PickupPointId, quota.ProductId)).ToHashSet();

        return [.. rows
            .Select(row => new PickupPointDto(
                row.Id,
                row.Code,
                row.Name,
                row.IsProvisional,
                row.MunicipalityName,
                row.ProvinceName,
                row.Address,
                row.Directions,
                row.Phone,
                [.. hours.Where(day => day.PickupPointId == row.Id).Select(day => new OpeningHourDto(day.WeekDay, Time(day.OpensAt), Time(day.ClosesAt)))],
                [.. products.Where(product => product.PickupPointId == row.Id).Select(product => product.ProductId)],
                [.. products.Where(product => product.PickupPointId == row.Id && !onSale.Contains((row.Id, product.ProductId))).Select(product => product.ProductId)],
                [.. quotas.Where(quota => quota.PickupPointId == row.Id && quota.AvailableQuantity is > 0 and < ContractPurchaseRules.MaxItemsPerLine).Select(quota => new ProductLastItemsDto(quota.ProductId, quota.AvailableQuantity))],
                [.. quotas.Where(quota => quota.PickupPointId == row.Id && quota.AvailableQuantity == 0 && quota.BackOnSaleOn >= today).Select(quota => new ProductBackOnSaleDto(quota.ProductId, quota.BackOnSaleOn!.Value))],
                row.Latitude,
                row.Longitude))
            .Where(point => productId is null || point.AvailableProductIds.Contains(productId.Value))];
    }

    private IQueryable<Product> ActiveProducts() => context.Set<Product>().AsNoTracking().Where(product => product.IsActive);

    private IQueryable<Municipality> CoveredMunicipalities() =>
        context.Set<Municipality>().AsNoTracking()
            .Where(municipality => municipality.IsActive && context.Set<PickupPoint>().Any(point => point.MunicipalityId == municipality.Id && point.IsActive));

    private static string Time(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);
}
