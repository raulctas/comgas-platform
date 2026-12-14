using System.Linq.Expressions;
using Comgas.BuildingBlocks.Domain.Paging;
using Comgas.BuildingBlocks.Domain.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Comgas.BuildingBlocks.Infrastructure.Persistence;

/// <summary>Repositorio de vistas y consultas: lee sin seguimiento de cambios (PER-02, PER-03).</summary>
public abstract class EfReadOnlyRepository(ComgasDbContextBase context) : IReadOnlyRepository
{
    protected IQueryable<T> From<T>()
        where T : class => context.Set<T>().AsNoTracking();

    /// <summary>
    /// Ordena, pagina y cuenta. Sin campo de orden se usa el primero de <paramref name="sortFields"/>; los nombres no
    /// distinguen mayúsculas, igual que la validación de PagedQuery.
    /// </summary>
    protected static async Task<IPagedEnumerable<T>> ToPagedEnumerable<T>(
        IQueryable<T> query,
        PagingFilters filters,
        IReadOnlyDictionary<string, Expression<Func<T, object?>>> sortFields,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(filters);
        ArgumentNullException.ThrowIfNull(sortFields);
        if (sortFields.Count == 0)
        {
            throw new ArgumentException("At least one sort field is required.", nameof(sortFields));
        }

        var sortBy = filters.SortBy ?? sortFields.Keys.First();
        var sort = sortFields.FirstOrDefault(field => string.Equals(field.Key, sortBy, StringComparison.OrdinalIgnoreCase)).Value
            ?? throw new ArgumentException($"'{sortBy}' is not a sort field.", nameof(filters));

        var totalCount = await query.CountAsync(cancellationToken);
        var ordered = filters.SortDirection == SortDirection.Descending ? query.OrderByDescending(sort) : query.OrderBy(sort);
        var items = await ordered.Skip(filters.PageIndex * filters.PageSize).Take(filters.PageSize).ToListAsync(cancellationToken);
        return new PagedEnumerable<T>(items, filters.PageIndex, filters.PageSize, totalCount);
    }
}
