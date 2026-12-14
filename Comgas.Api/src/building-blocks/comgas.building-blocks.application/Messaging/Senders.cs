using Comgas.BuildingBlocks.Domain.Events;

namespace Comgas.BuildingBlocks.Application.Messaging;

/// <summary>Lo único que usan los controllers y los workers para ejecutar un caso de uso (API-01).</summary>
public interface ICommandSender
{
    Task Send(ICommand command, CancellationToken cancellationToken);

    Task<TResult> Send<TResult>(ICommand<TResult> command, CancellationToken cancellationToken);
}

public interface IQuerySender
{
    Task<TResult> Send<TResult>(IQuery<TResult> query, CancellationToken cancellationToken);
}

public interface IDomainEventDispatcher
{
    /// <summary>Despacha a sus handlers los eventos con IsEager igual a <paramref name="eager"/>, en orden.</summary>
    Task Dispatch(IReadOnlyList<IDomainEvent> events, bool eager, CancellationToken cancellationToken);
}

/// <summary>
/// Paso que envuelve cada command y query, en el orden en que se registran (el primero, el más externo).
/// </summary>
public interface IPipelineBehavior
{
    Task<object?> Handle(object request, Func<Task<object?>> nextStep, CancellationToken cancellationToken);
}
