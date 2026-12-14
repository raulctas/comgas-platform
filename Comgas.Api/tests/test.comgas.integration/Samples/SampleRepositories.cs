using System.Linq.Expressions;
using Comgas.BuildingBlocks.Domain.Paging;
using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Integration.Tests.Samples;

internal sealed class SampleOrderRepository(SampleContext context) : EfRepository<SampleOrder>(context)
{
    protected override IQueryable<SampleOrder> Query => Set.Include(order => order.Lines);
}

/// <summary>Sin entidades internas: usa la consulta por defecto del repositorio base.</summary>
internal sealed class SampleCustomerRepository(SampleContext context) : EfRepository<SampleCustomer>(context);

internal sealed record SampleOrderFilters : PagingFilters
{
    public string? CodePrefix { get; init; }
}

internal sealed class SampleOrderReadRepository(SampleContext context) : EfReadOnlyRepository(context)
{
    private static readonly Dictionary<string, Expression<Func<SampleOrder, object?>>> SortFields = new()
    {
        ["code"] = order => order.Code,
        ["amount"] = order => order.Price.Amount,
    };

    public bool IsTracked(SampleContext context, SampleOrder order) => context.Entry(order).State != EntityState.Detached;

    public Task<List<SampleOrder>> GetAll(CancellationToken cancellationToken) => From<SampleOrder>().ToListAsync(cancellationToken);

    public Task<IPagedEnumerable<SampleOrder>> Search(SampleOrderFilters filters, CancellationToken cancellationToken) =>
        ToPagedEnumerable(
            From<SampleOrder>().Where(order => filters.CodePrefix == null || order.Code.StartsWith(filters.CodePrefix)),
            filters,
            SortFields,
            cancellationToken);

    public Task<IPagedEnumerable<SampleOrder>> SearchWith(
        SampleOrderFilters filters,
        IReadOnlyDictionary<string, Expression<Func<SampleOrder, object?>>> sortFields,
        CancellationToken cancellationToken) =>
        ToPagedEnumerable(From<SampleOrder>(), filters, sortFields, cancellationToken);

    public Task<IPagedEnumerable<SampleOrder>> SearchWithNulls(int which, CancellationToken cancellationToken) =>
        which switch
        {
            0 => ToPagedEnumerable<SampleOrder>(null!, new SampleOrderFilters(), SortFields, cancellationToken),
            1 => ToPagedEnumerable(From<SampleOrder>(), null!, SortFields, cancellationToken),
            _ => ToPagedEnumerable(From<SampleOrder>(), new SampleOrderFilters(), null!, cancellationToken),
        };
}
