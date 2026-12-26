using Comgas.BuildingBlocks.Domain.Persistence;

namespace Comgas.Domain.PickupPoints;

public interface IPickupPointRepository : IRepository<PickupPoint>
{
    Task<PickupPoint?> FindByCode(string code, CancellationToken cancellationToken);

    Task<IReadOnlyList<PickupPoint>> GetAll(CancellationToken cancellationToken);

    /// <summary>El orden de un punto nuevo: detrás de todos.</summary>
    Task<int> NextSortOrder(CancellationToken cancellationToken);

    /// <summary>
    /// Suma una versión aunque solo cambien el horario o los productos, que están en otras tablas: así se detecta que dos
    /// personas lo cambian a la vez.
    /// </summary>
    void MarkChanged(PickupPoint point);
}
