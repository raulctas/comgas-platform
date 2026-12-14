using Comgas.BuildingBlocks.Domain.Events;

namespace Comgas.BuildingBlocks.Domain.Entities;

public interface IHasDomainEvents
{
    IReadOnlyList<IDomainEvent> DomainEvents { get; }

    void ClearDomainEvents();
}
