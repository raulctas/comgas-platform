using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.Domain.Locations;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Infrastructure.Persistence.Repositories;

public sealed class ProductRepository(ComgasDbContext context) : EfRepository<Product>(context), IProductRepository
{
    public Task<Product?> FindBySlug(string slug, CancellationToken cancellationToken) =>
        Set.FirstOrDefaultAsync(product => product.Slug == slug, cancellationToken);

    public Task<bool> HasExisted(string slug, CancellationToken cancellationToken) =>
        Set.IgnoreQueryFilters().AnyAsync(product => product.Slug == slug, cancellationToken);

    public async Task<int> NextSortOrder(CancellationToken cancellationToken) =>
        (await Set.MaxAsync(product => (int?)product.SortOrder, cancellationToken) ?? 0) + 1;
}

public sealed class MunicipalityRepository(ComgasDbContext context) : EfRepository<Municipality>(context), IMunicipalityRepository
{
    public Task<Municipality?> FindByName(string provinceName, string municipalityName, CancellationToken cancellationToken) =>
        context.Set<Municipality>()
            .Join(context.Set<Province>().Where(province => province.Name == provinceName), municipality => municipality.ProvinceId, province => province.Id, (municipality, _) => municipality)
            .FirstOrDefaultAsync(municipality => municipality.Name == municipalityName, cancellationToken);
}

public sealed class PickupPointRepository(ComgasDbContext context) : EfRepository<PickupPoint>(context), IPickupPointRepository
{
    protected override IQueryable<PickupPoint> Query => Set.Include(point => point.OpeningHours).Include("_availableProducts").AsSplitQuery();

    public Task<PickupPoint?> FindByCode(string code, CancellationToken cancellationToken) =>
        Query.FirstOrDefaultAsync(point => point.Code == code, cancellationToken);

    public async Task<IReadOnlyList<PickupPoint>> GetAll(CancellationToken cancellationToken) =>
        await Query.ToListAsync(cancellationToken);

    public async Task<int> NextSortOrder(CancellationToken cancellationToken) =>
        (await Set.MaxAsync(point => (int?)point.SortOrder, cancellationToken) ?? 0) + 1;

    public void MarkChanged(PickupPoint point) => context.Entry(point).State = EntityState.Modified;
}
