using Comgas.BuildingBlocks.Domain.Persistence;

namespace Comgas.Domain.Locations;

public interface IMunicipalityRepository : IRepository<Municipality>
{
    Task<Municipality?> FindByName(string provinceName, string municipalityName, CancellationToken cancellationToken);
}
