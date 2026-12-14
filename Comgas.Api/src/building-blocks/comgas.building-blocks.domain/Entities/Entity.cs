using Comgas.BuildingBlocks.Domain.Exceptions;

namespace Comgas.BuildingBlocks.Domain.Entities;

/// <summary>Entidad auditable con borrado lógico. Dos entidades son iguales si son del mismo tipo y tienen el mismo Id.</summary>
public abstract class Entity<TId> : IAuditableEntity
    where TId : notnull
{
    /// <summary>Para EF Core.</summary>
    protected Entity()
    {
        Id = default!;
    }

    protected Entity(TId id)
    {
        Id = id;
    }

    public TId Id { get; protected init; }

    public DateTime CreatedAt { get; protected set; }

    public Guid? CreatedBy { get; protected set; }

    public DateTime? UpdatedAt { get; protected set; }

    public Guid? UpdatedBy { get; protected set; }

    public bool Deleted { get; protected set; }

    public DateTime? DeletedAt { get; protected set; }

    public Guid? DeletedBy { get; protected set; }

    /// <summary>Las entidades que no se pueden borrar nunca (OrderEvent, Payment) devuelven false.</summary>
    protected virtual bool CanBeDeleted => true;

    public virtual void Delete()
    {
        if (!CanBeDeleted)
        {
            throw new ComgasException(ComgasErrorType.EntityCannotBeDeleted, $"{GetType().Name} cannot be deleted.");
        }

        Deleted = true;
    }

    public override bool Equals(object? obj) =>
        obj is Entity<TId> other && other.GetType() == GetType() && EqualityComparer<TId>.Default.Equals(Id, other.Id);

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);

    void IAuditableEntity.MarkCreated(DateTime at, Guid? by)
    {
        CreatedAt = at;
        CreatedBy = by;
    }

    void IAuditableEntity.MarkUpdated(DateTime at, Guid? by)
    {
        UpdatedAt = at;
        UpdatedBy = by;
    }

    void IAuditableEntity.MarkDeleted(DateTime at, Guid? by)
    {
        Deleted = true;
        DeletedAt = at;
        DeletedBy = by;
    }
}

/// <summary>Entidad con Id Guid versión 7: nace en el dominio y se ordena por fecha de creación.</summary>
public abstract class Entity : Entity<Guid>
{
    protected Entity()
        : base(Guid.CreateVersion7())
    {
    }

    protected Entity(Guid id)
        : base(id)
    {
    }
}
