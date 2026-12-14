namespace Comgas.BuildingBlocks.Domain.Paging;

/// <summary>Página y orden que reciben los repositorios de solo lectura.</summary>
public abstract record PagingFilters
{
    public int PageIndex { get; init; }

    public int PageSize { get; init; } = 20;

    public string? SortBy { get; init; }

    public SortDirection SortDirection { get; init; }
}
