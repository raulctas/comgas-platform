using System.Collections;

namespace Comgas.BuildingBlocks.Domain.Paging;

public sealed class PagedEnumerable<T> : IPagedEnumerable<T>
{
    private readonly IReadOnlyList<T> _items;

    public PagedEnumerable(IEnumerable<T> items, int pageIndex, int pageSize, int totalCount)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentOutOfRangeException.ThrowIfNegative(pageIndex);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageSize);
        ArgumentOutOfRangeException.ThrowIfNegative(totalCount);

        _items = [.. items];
        PageIndex = pageIndex;
        PageSize = pageSize;
        TotalCount = totalCount;
    }

    public int PageIndex { get; }

    public int PageSize { get; }

    public int TotalCount { get; }

    public int TotalPages => (TotalCount + PageSize - 1) / PageSize;

    public int Count => _items.Count;

    public T this[int index] => _items[index];

    public IPagedEnumerable<TResult> Map<TResult>(Func<T, TResult> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return new PagedEnumerable<TResult>(_items.Select(map), PageIndex, PageSize, TotalCount);
    }

    public IEnumerator<T> GetEnumerator() => _items.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
