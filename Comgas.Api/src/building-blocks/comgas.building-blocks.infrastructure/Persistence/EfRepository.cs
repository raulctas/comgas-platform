using System.Linq.Expressions;
using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Comgas.BuildingBlocks.Infrastructure.Persistence;

/// <summary>Repositorio de un agregado con EF Core. Nunca llama a SaveChanges: eso lo hace la unidad de trabajo (PER-07).</summary>
public abstract class EfRepository<TAggregate, TId>(ComgasDbContextBase context) : IRepository<TAggregate, TId>
    where TAggregate : AggregateRoot<TId>
    where TId : notnull
{
    protected DbSet<TAggregate> Set => context.Set<TAggregate>();

    /// <summary>Las raíces con entidades internas lo sobrescriben para incluirlas (Include y AsSplitQuery).</summary>
    protected virtual IQueryable<TAggregate> Query => Set;

    public async Task<TAggregate> GetById(TId id, CancellationToken cancellationToken) =>
        await FindById(id, cancellationToken) ?? throw new NotFoundException(typeof(TAggregate).Name, id);

    public Task<TAggregate?> FindById(TId id, CancellationToken cancellationToken) =>
        Query.FirstOrDefaultAsync(HasId(id), cancellationToken);

    public async Task<IReadOnlyList<TAggregate>> GetByIds(IReadOnlyCollection<TId> ids, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);
        return await Query.Where(aggregate => ids.Contains(aggregate.Id)).ToListAsync(cancellationToken);
    }

    public void Insert(TAggregate aggregate) => Set.Add(aggregate);

    /// <summary>Un agregado cargado por este contexto ya se sigue; solo hay que adjuntar uno que venga de fuera.</summary>
    public void Update(TAggregate aggregate)
    {
        ArgumentNullException.ThrowIfNull(aggregate);
        if (context.Entry(aggregate).State == EntityState.Detached)
        {
            Set.Update(aggregate);
        }
    }

    public async Task DeleteById(TId id, CancellationToken cancellationToken) => (await GetById(id, cancellationToken)).Delete();

    /// <summary>aggregate => aggregate.Id == id, con el id como parámetro de la consulta.</summary>
    private static Expression<Func<TAggregate, bool>> HasId(TId id)
    {
        var aggregate = Expression.Parameter(typeof(TAggregate), "aggregate");
        Expression<Func<TId>> parameter = () => id;
        var body = Expression.Equal(Expression.Property(aggregate, nameof(Entity<TId>.Id)), parameter.Body);
        return Expression.Lambda<Func<TAggregate, bool>>(body, aggregate);
    }
}

/// <summary>Repositorio de un agregado con Id Guid.</summary>
public abstract class EfRepository<TAggregate>(ComgasDbContextBase context) : EfRepository<TAggregate, Guid>(context), IRepository<TAggregate>
    where TAggregate : AggregateRoot<Guid>;
