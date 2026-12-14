using System.ComponentModel.DataAnnotations;
using Comgas.BuildingBlocks.Domain.Paging;

namespace Comgas.BuildingBlocks.Application.Messaging;

#pragma warning disable CA1040 // Las interfaces marcadoras dicen al mediator qué handler buscar.

/// <summary>Command sin resultado.</summary>
public interface ICommand;

/// <summary>Command que devuelve un resultado (normalmente un DTO).</summary>
public interface ICommand<TResult>;

public interface IQuery<TResult>;

#pragma warning restore CA1040

/// <summary>Command que no se repite con la misma clave (CON-06): la segunda vez devuelve el resultado de la primera.</summary>
public interface IIdempotentCommand
{
    Guid IdempotencyKey { get; }
}

public abstract record Command : ICommand;

public abstract record Command<TResult> : ICommand<TResult>;

public abstract record Query<TResult> : IQuery<TResult>;

/// <summary>Query paginada: valida la página (API-14) y el campo de orden (API-15).</summary>
public abstract record PagedQuery<TItem> : Query<IPagedEnumerable<TItem>>, IValidatableObject
{
    [Range(0, int.MaxValue)]
    public int PageIndex { get; init; }

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;

    public string? SortBy { get; init; }

    public SortDirection SortDirection { get; init; }

    /// <summary>El campo de orden pedido o, si no se pidió, el de por defecto.</summary>
    public string EffectiveSortBy => SortBy ?? DefaultSortField;

    protected abstract IReadOnlySet<string> AllowedSortFields { get; }

    protected abstract string DefaultSortField { get; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SortBy is not null && !AllowedSortFields.Contains(SortBy))
        {
            yield return new ValidationResult($"'{SortBy}' is not a valid sort field.", [nameof(SortBy)]);
        }
    }
}
