using System.Diagnostics.CodeAnalysis;
using Comgas.BuildingBlocks.Domain.Events;
using Comgas.BuildingBlocks.Domain.Persistence;

namespace Comgas.BuildingBlocks.Application.Messaging;

public interface ICommandHandler<in TCommand>
    where TCommand : ICommand
{
    Task Handle(TCommand command, CancellationToken cancellationToken);
}

public interface ICommandHandler<in TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    Task<TResult> Handle(TCommand command, CancellationToken cancellationToken);
}

public interface IQueryHandler<in TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    Task<TResult> Handle(TQuery query, CancellationToken cancellationToken);
}

[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "Nombre del diseño: maneja eventos de dominio, no es un delegado.")]
public interface IDomainEventHandler<in TEvent>
    where TEvent : IDomainEvent
{
    Task Handle(TEvent domainEvent, CancellationToken cancellationToken);
}

/// <summary>
/// Base de los command handlers. Los repositorios, servicios y mappers llegan por el constructor primario del handler,
/// que es sealed (NET-04, NET-05).
/// </summary>
public abstract class CommandHandler<TCommand>(IUnitOfWork unitOfWork) : ICommandHandler<TCommand>
    where TCommand : ICommand
{
    protected IUnitOfWork UnitOfWork => unitOfWork;

    public abstract Task Handle(TCommand command, CancellationToken cancellationToken);
}

public abstract class CommandHandler<TCommand, TResult>(IUnitOfWork unitOfWork) : ICommandHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    protected IUnitOfWork UnitOfWork => unitOfWork;

    public abstract Task<TResult> Handle(TCommand command, CancellationToken cancellationToken);
}

public abstract class QueryHandler<TQuery, TResult> : IQueryHandler<TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    public abstract Task<TResult> Handle(TQuery query, CancellationToken cancellationToken);
}

[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "Nombre del diseño: maneja eventos de dominio, no es un delegado.")]
public abstract class DomainEventHandler<TEvent> : IDomainEventHandler<TEvent>
    where TEvent : IDomainEvent
{
    public abstract Task Handle(TEvent domainEvent, CancellationToken cancellationToken);
}
