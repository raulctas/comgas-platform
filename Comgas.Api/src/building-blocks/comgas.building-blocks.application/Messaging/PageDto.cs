namespace Comgas.BuildingBlocks.Application.Messaging;

/// <summary>Una página de resultados con el total, para que la web pinte el paginador (API-14).</summary>
public sealed record PageDto<TItem>(int PageIndex, int PageSize, int TotalCount, IReadOnlyList<TItem> Items)
{
    public int TotalPages => (TotalCount + PageSize - 1) / PageSize;
}
