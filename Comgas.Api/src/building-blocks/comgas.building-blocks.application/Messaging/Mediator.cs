using System.Collections.Concurrent;
using System.Reflection;
using Comgas.BuildingBlocks.Domain.Events;

namespace Comgas.BuildingBlocks.Application.Messaging;

/// <summary>
/// Busca en el contenedor el handler del tipo exacto del command, la query o el evento, y ejecuta los commands y las
/// queries a través de los comportamientos registrados.
/// </summary>
public sealed class Mediator(IServiceProvider serviceProvider, IEnumerable<IPipelineBehavior> behaviors)
    : ICommandSender, IQuerySender, IDomainEventDispatcher
{
    private static readonly ConcurrentDictionary<Type, Invoker> Invokers = new();

    private readonly IPipelineBehavior[] _behaviors = [.. behaviors];

    private delegate Task<object?> Invoker(object handler, object request, CancellationToken cancellationToken);

    public Task Send(ICommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var handlerType = typeof(ICommandHandler<>).MakeGenericType(command.GetType());
        return Execute(command, handlerType, nameof(InvokeCommand), cancellationToken);
    }

    public async Task<TResult> Send<TResult>(ICommand<TResult> command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(command.GetType(), typeof(TResult));
        return (TResult)(await Execute(command, handlerType, nameof(InvokeCommandWithResult), cancellationToken))!;
    }

    public async Task<TResult> Send<TResult>(IQuery<TResult> query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var handlerType = typeof(IQueryHandler<,>).MakeGenericType(query.GetType(), typeof(TResult));
        return (TResult)(await Execute(query, handlerType, nameof(InvokeQuery), cancellationToken))!;
    }

    public async Task Dispatch(IReadOnlyList<IDomainEvent> events, bool eager, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(events);
        foreach (var domainEvent in events.Where(e => e.IsEager == eager))
        {
            var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(domainEvent.GetType());
            var handlers = (IEnumerable<object>?)serviceProvider.GetService(typeof(IEnumerable<>).MakeGenericType(handlerType)) ?? [];
            var invoker = GetInvoker(handlerType, nameof(InvokeDomainEvent));
            foreach (var handler in handlers)
            {
                await invoker(handler, domainEvent, cancellationToken);
            }
        }
    }

    private Task<object?> Execute(object request, Type handlerType, string invokerName, CancellationToken cancellationToken)
    {
        var handler = serviceProvider.GetService(handlerType)
            ?? throw new InvalidOperationException($"No handler is registered for {request.GetType().Name}.");
        var invoker = GetInvoker(handlerType, invokerName);

        Func<Task<object?>> pipeline = () => invoker(handler, request, cancellationToken);
        for (var index = _behaviors.Length - 1; index >= 0; index--)
        {
            var behavior = _behaviors[index];
            var nextStep = pipeline;
            pipeline = () => behavior.Handle(request, nextStep, cancellationToken);
        }

        return pipeline();
    }

    private static Invoker GetInvoker(Type handlerType, string invokerName) =>
        Invokers.GetOrAdd(handlerType, type => CreateInvoker(type, invokerName));

    private static Invoker CreateInvoker(Type handlerType, string invokerName)
    {
        var method = typeof(Mediator).GetMethod(invokerName, BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(handlerType.GetGenericArguments());
        return method.CreateDelegate<Invoker>();
    }

    private static async Task<object?> InvokeCommand<TCommand>(object handler, object request, CancellationToken cancellationToken)
        where TCommand : ICommand
    {
        await ((ICommandHandler<TCommand>)handler).Handle((TCommand)request, cancellationToken);
        return null;
    }

    private static async Task<object?> InvokeCommandWithResult<TCommand, TResult>(object handler, object request, CancellationToken cancellationToken)
        where TCommand : ICommand<TResult> =>
        await ((ICommandHandler<TCommand, TResult>)handler).Handle((TCommand)request, cancellationToken);

    private static async Task<object?> InvokeQuery<TQuery, TResult>(object handler, object request, CancellationToken cancellationToken)
        where TQuery : IQuery<TResult> =>
        await ((IQueryHandler<TQuery, TResult>)handler).Handle((TQuery)request, cancellationToken);

    private static async Task<object?> InvokeDomainEvent<TEvent>(object handler, object request, CancellationToken cancellationToken)
        where TEvent : IDomainEvent
    {
        await ((IDomainEventHandler<TEvent>)handler).Handle((TEvent)request, cancellationToken);
        return null;
    }
}
