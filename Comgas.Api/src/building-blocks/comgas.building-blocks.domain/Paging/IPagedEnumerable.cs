namespace Comgas.BuildingBlocks.Domain.Paging;

/// <summary>Una página de resultados con el total, para que la web pinte el paginador.</summary>
public interface IPagedEnumerable<out T> : IReadOnlyList<T>
{
    int PageIndex { get; }

    int PageSize { get; }

    int TotalCount { get; }

    int TotalPages { get; }

    IPagedEnumerable<TResult> Map<TResult>(Func<T, TResult> map);
}
