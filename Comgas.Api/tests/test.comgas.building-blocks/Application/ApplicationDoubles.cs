using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Events;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Tests.Domain;

namespace Comgas.BuildingBlocks.Tests.Application;

/// <summary>Lo que han hecho los handlers y los comportamientos, en orden.</summary>
internal sealed class CallLog
{
    public List<string> Entries { get; } = [];
}

internal sealed record PingCommand(string Text) : Command;

internal sealed record DoubleCommand(int Value) : Command<int>;

internal sealed record EchoQuery(string Text) : Query<string>;

internal sealed record UnhandledCommand : Command;

internal sealed record UnhandledResultCommand : Command<int>;

internal sealed record UnhandledQuery : Query<int>;

internal sealed record UnhandledEvent(DateTime OccurredAt) : DomainEvent(OccurredAt);

internal sealed class PingCommandHandler(IUnitOfWork unitOfWork, CallLog log) : CommandHandler<PingCommand>(unitOfWork)
{
    public override async Task Handle(PingCommand command, CancellationToken cancellationToken)
    {
        log.Entries.Add($"Ping:{command.Text}");
        await UnitOfWork.CommitAsync(cancellationToken);
    }
}

internal sealed class DoubleCommandHandler(IUnitOfWork unitOfWork) : CommandHandler<DoubleCommand, int>(unitOfWork)
{
    public override async Task<int> Handle(DoubleCommand command, CancellationToken cancellationToken)
    {
        await UnitOfWork.CommitAsync(cancellationToken);
        return command.Value * 2;
    }
}

internal sealed class EchoQueryHandler : QueryHandler<EchoQuery, string>
{
    public override Task<string> Handle(EchoQuery query, CancellationToken cancellationToken) => Task.FromResult($"echo:{query.Text}");
}

internal sealed class FirstSampleEventHandler(CallLog log) : DomainEventHandler<SampleEvent>
{
    public override Task Handle(SampleEvent domainEvent, CancellationToken cancellationToken)
    {
        log.Entries.Add("First:SampleEvent");
        return Task.CompletedTask;
    }
}

internal sealed class SecondSampleEventHandler(CallLog log) : DomainEventHandler<SampleEvent>
{
    public override Task Handle(SampleEvent domainEvent, CancellationToken cancellationToken)
    {
        log.Entries.Add("Second:SampleEvent");
        return Task.CompletedTask;
    }
}

internal sealed class EagerEventHandler(CallLog log) : DomainEventHandler<SampleEagerEvent>
{
    public override Task Handle(SampleEagerEvent domainEvent, CancellationToken cancellationToken)
    {
        log.Entries.Add("Eager:SampleEagerEvent");
        return Task.CompletedTask;
    }
}

/// <summary>Los handlers abstractos y los genéricos abiertos no se registran.</summary>
internal abstract class AbstractEchoHandler : QueryHandler<EchoQuery, string>;

internal sealed class OpenGenericEventHandler<TEvent> : DomainEventHandler<TEvent>
    where TEvent : IDomainEvent
{
    public override Task Handle(TEvent domainEvent, CancellationToken cancellationToken) => Task.CompletedTask;
}

internal sealed class RecordingBehavior(string name, CallLog log) : IPipelineBehavior
{
    public async Task<object?> Handle(object request, Func<Task<object?>> nextStep, CancellationToken cancellationToken)
    {
        log.Entries.Add($"{name}:before");
        var result = await nextStep();
        log.Entries.Add($"{name}:after");
        return result;
    }
}

internal sealed record SampleResult(Guid Id, string Name);

internal sealed record PlaceSampleCommand(Guid IdempotencyKey, string Name) : Command<SampleResult>, IIdempotentCommand;

internal sealed record ResendSampleCommand(Guid IdempotencyKey) : Command, IIdempotentCommand;
