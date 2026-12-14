using Comgas.BuildingBlocks.Domain.Events;

namespace Comgas.BuildingBlocks.Domain.Entities;

/// <summary>Raíz de agregado: acumula eventos de dominio y, al borrarse, borra sus entidades internas.</summary>
public abstract class AggregateRoot<TId> : Entity<TId>, IHasDomainEvents
    where TId : notnull
{
    private readonly List<IDomainEvent> _domainEvents = [];

    /// <summary>Para EF Core.</summary>
    protected AggregateRoot()
    {
    }

    protected AggregateRoot(TId id)
        : base(id)
    {
    }

    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents;

    public void ClearDomainEvents() => _domainEvents.Clear();

    public override void Delete()
    {
        base.Delete();
        foreach (var child in GetChildEntities())
        {
            if (!child.Deleted)
            {
                child.Delete();
            }
        }
    }

    protected void AddDomainEvent(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _domainEvents.Add(domainEvent);
    }

    /// <summary>Cada raíz enumera aquí sus entidades internas.</summary>
    protected virtual IEnumerable<IEntity> GetChildEntities() => [];
}

/// <summary>Raíz de agregado con Id Guid versión 7.</summary>
public abstract class AggregateRoot : AggregateRoot<Guid>
{
    protected AggregateRoot()
        : base(Guid.CreateVersion7())
    {
    }

    protected AggregateRoot(Guid id)
        : base(id)
    {
    }
}
