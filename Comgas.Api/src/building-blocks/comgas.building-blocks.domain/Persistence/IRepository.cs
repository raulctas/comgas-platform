using Comgas.BuildingBlocks.Domain.Entities;

namespace Comgas.BuildingBlocks.Domain.Persistence;

/// <summary>Repositorio de un agregado. Nunca guarda: eso lo hace la unidad de trabajo (PER-07).</summary>
public interface IRepository<TAggregate, in TId>
    where TAggregate : AggregateRoot<TId>
    where TId : notnull
{
    /// <summary>Lanza NotFoundException si no existe o está borrado.</summary>
    Task<TAggregate> GetById(TId id, CancellationToken cancellationToken);

    Task<TAggregate?> FindById(TId id, CancellationToken cancellationToken);

    Task<IReadOnlyList<TAggregate>> GetByIds(IReadOnlyCollection<TId> ids, CancellationToken cancellationToken);

    void Insert(TAggregate aggregate);

    void Update(TAggregate aggregate);

    /// <summary>Borrado lógico: llama a Delete() del agregado.</summary>
    Task DeleteById(TId id, CancellationToken cancellationToken);
}

/// <summary>Repositorio de un agregado con Id Guid.</summary>
public interface IRepository<TAggregate> : IRepository<TAggregate, Guid>
    where TAggregate : AggregateRoot<Guid>;
