using System.Linq.Expressions;
using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Domain.Events;
using Comgas.BuildingBlocks.Domain.Paging;
using Comgas.BuildingBlocks.Domain.Specifications;
using Comgas.BuildingBlocks.Domain.ValueObjects;

namespace Comgas.BuildingBlocks.Tests.Domain;

internal sealed class SampleEntity : Entity
{
    public SampleEntity()
    {
    }

    public SampleEntity(Guid id)
        : base(id)
    {
    }
}

internal sealed class OtherSampleEntity(Guid id) : Entity(id);

/// <summary>Como la crea EF Core: con el constructor sin Id.</summary>
internal sealed class MaterializedEntity : Entity<int>;

internal sealed class UndeletableEntity : Entity
{
    protected override bool CanBeDeleted => false;
}

internal sealed class CountingChild : Entity
{
    public int DeleteCalls { get; private set; }

    public override void Delete()
    {
        DeleteCalls++;
        base.Delete();
    }
}

internal sealed class SampleAggregate : AggregateRoot
{
    private readonly List<CountingChild> _children = [];

    public SampleAggregate()
    {
    }

    public SampleAggregate(Guid id)
        : base(id)
    {
    }

    public IReadOnlyList<CountingChild> Children => _children;

    public CountingChild AddChild()
    {
        var child = new CountingChild();
        _children.Add(child);
        return child;
    }

    public void Raise(IDomainEvent domainEvent) => AddDomainEvent(domainEvent);

    protected override IEnumerable<IEntity> GetChildEntities() => _children;
}

/// <summary>Raíz sin entidades internas: usa GetChildEntities por defecto.</summary>
internal sealed class LeafAggregate : AggregateRoot;

internal sealed class MaterializedAggregate : AggregateRoot<int>;

internal sealed record SampleEvent(DateTime OccurredAt) : DomainEvent(OccurredAt);

internal sealed record SampleEagerEvent(DateTime OccurredAt) : DomainEvent(OccurredAt)
{
    public override bool IsEager => true;
}

internal sealed class SampleMoney(decimal amount, string currency) : ValueObject
{
    public decimal Amount { get; } = amount;

    public string Currency { get; } = currency;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }
}

internal sealed class OtherValueObject(decimal amount, string currency) : ValueObject
{
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return amount;
        yield return currency;
    }
}

internal sealed class IsEven : Specification<int>
{
    public int Evaluations { get; private set; }

    public override Expression<Func<int, bool>> ToExpression()
    {
        Evaluations++;
        return number => number % 2 == 0;
    }
}

internal sealed class IsPositive : Specification<int>
{
    public override Expression<Func<int, bool>> ToExpression() => value => value > 0;
}

/// <summary>Con una lambda interior: su parámetro no es el de la especificación y no se debe sustituir.</summary>
internal sealed class HasDivisorIn(int[] divisors) : Specification<int>
{
    public override Expression<Func<int, bool>> ToExpression() => number => divisors.Any(divisor => number % divisor == 0);
}

internal sealed record SampleFilters : PagingFilters;
