using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Events;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Tests.Domain;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Comgas.BuildingBlocks.Tests.Application;

[TestClass]
public sealed class TestMediator
{
    private static readonly DateTime At = new(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc);

    private readonly CallLog _log = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly CancellationToken _cancellationToken = new CancellationTokenSource().Token;

    [TestMethod]
    public async Task SendRunsTheCommandHandler()
    {
        using var provider = BuildProvider();
        var mediator = new Mediator(provider, []);

        await mediator.Send(new PingCommand("hello"), _cancellationToken);

        CollectionAssert.AreEqual(new[] { "Ping:hello" }, _log.Entries);
        _unitOfWork.Verify(unitOfWork => unitOfWork.CommitAsync(_cancellationToken), Times.Once());
    }

    [TestMethod]
    public async Task SendReturnsTheResultOfTheCommandHandler()
    {
        using var provider = BuildProvider();
        var mediator = new Mediator(provider, []);

        var result = await mediator.Send(new DoubleCommand(21), _cancellationToken);

        Assert.AreEqual(42, result);
    }

    [TestMethod]
    public async Task SendReturnsTheResultOfTheQueryHandler()
    {
        using var provider = BuildProvider();
        IQuerySender sender = new Mediator(provider, []);

        var result = await sender.Send(new EchoQuery("hi"), _cancellationToken);

        Assert.AreEqual("echo:hi", result);
    }

    [TestMethod]
    public async Task SendRunsBehaviorsInRegistrationOrder()
    {
        using var provider = BuildProvider();
        var mediator = new Mediator(provider, [new RecordingBehavior("Outer", _log), new RecordingBehavior("Inner", _log)]);

        await mediator.Send(new PingCommand("hello"), _cancellationToken);

        CollectionAssert.AreEqual(
            new[] { "Outer:before", "Inner:before", "Ping:hello", "Inner:after", "Outer:after" },
            _log.Entries);
    }

    [TestMethod]
    public async Task SendThrowsWhenNoHandlerIsRegistered()
    {
        using var provider = BuildProvider();
        var mediator = new Mediator(provider, []);

        var exception = await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => mediator.Send(new UnhandledCommand(), _cancellationToken));
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => mediator.Send(new UnhandledResultCommand(), _cancellationToken));
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() => mediator.Send(new UnhandledQuery(), _cancellationToken));

        Assert.AreEqual("No handler is registered for UnhandledCommand.", exception.Message);
    }

    [TestMethod]
    public async Task SendThrowsWhenRequestIsNull()
    {
        using var provider = BuildProvider();
        var mediator = new Mediator(provider, []);

        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => mediator.Send((ICommand)null!, _cancellationToken));
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => mediator.Send((ICommand<int>)null!, _cancellationToken));
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => mediator.Send((IQuery<int>)null!, _cancellationToken));
    }

    [TestMethod]
    public async Task DispatchRunsEveryHandlerOfTheNonEagerEvents()
    {
        using var provider = BuildProvider();
        var mediator = new Mediator(provider, []);

        await mediator.Dispatch([new SampleEvent(At), new SampleEagerEvent(At)], eager: false, _cancellationToken);

        CollectionAssert.AreEqual(new[] { "First:SampleEvent", "Second:SampleEvent" }, _log.Entries);
    }

    [TestMethod]
    public async Task DispatchRunsOnlyTheEagerEventsWhenEager()
    {
        using var provider = BuildProvider();
        var mediator = new Mediator(provider, []);

        await mediator.Dispatch([new SampleEvent(At), new SampleEagerEvent(At)], eager: true, _cancellationToken);

        CollectionAssert.AreEqual(new[] { "Eager:SampleEagerEvent" }, _log.Entries);
    }

    [TestMethod]
    public async Task DispatchIgnoresEventsWithoutHandlers()
    {
        using var provider = BuildProvider();
        var mediator = new Mediator(provider, []);

        await mediator.Dispatch([new UnhandledEvent(At)], eager: false, _cancellationToken);

        Assert.AreEqual(0, _log.Entries.Count);
    }

    [TestMethod]
    public async Task DispatchIgnoresAProviderThatReturnsNothing()
    {
        var mediator = new Mediator(Mock.Of<IServiceProvider>(), []);

        await mediator.Dispatch([new SampleEvent(At)], eager: false, _cancellationToken);

        Assert.AreEqual(0, _log.Entries.Count);
    }

    [TestMethod]
    public async Task DispatchThrowsWhenEventsAreNull()
    {
        using var provider = BuildProvider();
        var mediator = new Mediator(provider, []);

        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => mediator.Dispatch(null!, eager: false, _cancellationToken));
    }

    private ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddSingleton(_log);
        services.AddSingleton(_unitOfWork.Object);
        services.AddScoped<ICommandHandler<PingCommand>, PingCommandHandler>();
        services.AddScoped<ICommandHandler<DoubleCommand, int>, DoubleCommandHandler>();
        services.AddScoped<IQueryHandler<EchoQuery, string>, EchoQueryHandler>();
        services.AddScoped<IDomainEventHandler<SampleEvent>, FirstSampleEventHandler>();
        services.AddScoped<IDomainEventHandler<SampleEvent>, SecondSampleEventHandler>();
        services.AddScoped<IDomainEventHandler<SampleEagerEvent>, EagerEventHandler>();
        return services.BuildServiceProvider();
    }
}
