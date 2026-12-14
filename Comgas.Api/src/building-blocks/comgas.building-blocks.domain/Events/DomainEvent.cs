namespace Comgas.BuildingBlocks.Domain.Events;

public abstract record DomainEvent(DateTime OccurredAt) : IDomainEvent
{
    public virtual bool IsEager => false;
}
