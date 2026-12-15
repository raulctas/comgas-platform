using Comgas.BuildingBlocks.Domain.Persistence;

namespace Comgas.Domain.PickupPoints;

public interface IPickupPointRepository : IRepository<PickupPoint>
{
    Task<PickupPoint?> FindByCode(string code, CancellationToken cancellationToken);
}
