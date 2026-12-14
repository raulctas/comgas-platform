using Comgas.BuildingBlocks.Application.Behaviors;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.BuildingBlocks.Host.DependencyInjection;
using Comgas.BuildingBlocks.Tests.Application;
using Comgas.BuildingBlocks.Tests.Domain;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Comgas.BuildingBlocks.Tests.Host;

[TestClass]
public sealed class TestMediatorServiceCollectionExtensions
{
    private static readonly System.Reflection.Assembly TestAssembly = typeof(TestMediatorServiceCollectionExtensions).Assembly;

    [TestMethod]
    public void AddComgasMediatorPutsOneMediatorBehindTheSenders()
    {
        using var provider = new ServiceCollection().AddLogging().AddComgasMediator().BuildServiceProvider();
        using var scope = provider.CreateScope();

        var mediator = scope.ServiceProvider.GetRequiredService<Mediator>();

        Assert.AreSame(mediator, scope.ServiceProvider.GetRequiredService<ICommandSender>());
        Assert.AreSame(mediator, scope.ServiceProvider.GetRequiredService<IQuerySender>());
        Assert.AreSame(mediator, scope.ServiceProvider.GetRequiredService<IDomainEventDispatcher>());
    }

    [TestMethod]
    public void AddComgasMediatorRegistersTheHandlersOfTheAssemblies()
    {
        var services = new ServiceCollection().AddComgasMediator(TestAssembly, TestAssembly);

        AssertRegistered(services, typeof(ICommandHandler<PingCommand>), typeof(PingCommandHandler));
        AssertRegistered(services, typeof(ICommandHandler<DoubleCommand, int>), typeof(DoubleCommandHandler));
        AssertRegistered(services, typeof(IQueryHandler<EchoQuery, string>), typeof(EchoQueryHandler));
        AssertRegistered(services, typeof(IDomainEventHandler<SampleEvent>), typeof(FirstSampleEventHandler));
        AssertRegistered(services, typeof(IDomainEventHandler<SampleEvent>), typeof(SecondSampleEventHandler));
        AssertRegistered(services, typeof(IDomainEventHandler<SampleEagerEvent>), typeof(EagerEventHandler));
    }

    [TestMethod]
    public void AddComgasMediatorSkipsAbstractAndOpenGenericHandlers()
    {
        var services = new ServiceCollection().AddComgasMediator(TestAssembly);

        Assert.IsFalse(services.Any(descriptor => descriptor.ImplementationType == typeof(AbstractEchoHandler)));
        Assert.IsFalse(services.Any(descriptor => descriptor.ImplementationType == typeof(OpenGenericEventHandler<>)));
    }

    [TestMethod]
    public void AddComgasMediatorThrowsWhenARequestHasTwoHandlers()
    {
        var services = new ServiceCollection().AddComgasMediator(TestAssembly);

        var exception = Assert.ThrowsException<InvalidOperationException>(() => services.AddComgasMediator(TestAssembly));

        StringAssert.EndsWith(exception.Message, "has more than one handler.");
    }

    [TestMethod]
    public void AddComgasMediatorRegistersOnlyTheLoggingBehavior()
    {
        using var provider = new ServiceCollection().AddLogging().AddComgasMediator().BuildServiceProvider();
        using var scope = provider.CreateScope();

        var behaviors = scope.ServiceProvider.GetServices<IPipelineBehavior>().Select(behavior => behavior.GetType()).ToArray();

        CollectionAssert.AreEqual(new[] { typeof(LoggingBehavior) }, behaviors);
    }

    [TestMethod]
    public void AddComgasIdempotencyAddsItsBehaviorAfterLogging()
    {
        var services = new ServiceCollection().AddLogging().AddComgasMediator().AddComgasIdempotency();
        services.AddSingleton(Mock.Of<IIdempotencyStore>());
        services.AddSingleton(Mock.Of<IDateTimeProvider>());
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var behaviors = scope.ServiceProvider.GetServices<IPipelineBehavior>().Select(behavior => behavior.GetType()).ToArray();

        CollectionAssert.AreEqual(new[] { typeof(LoggingBehavior), typeof(IdempotencyBehavior) }, behaviors);
    }

    [TestMethod]
    public void ExtensionsThrowWhenArgumentsAreNull()
    {
        Assert.ThrowsException<ArgumentNullException>(() => ((IServiceCollection)null!).AddComgasMediator());
        Assert.ThrowsException<ArgumentNullException>(() => new ServiceCollection().AddComgasMediator(null!));
        Assert.ThrowsException<ArgumentNullException>(() => ((IServiceCollection)null!).AddComgasIdempotency());
    }

    private static void AssertRegistered(IServiceCollection services, Type serviceType, Type implementationType) =>
        Assert.AreEqual(
            1,
            services.Count(descriptor => descriptor.ServiceType == serviceType && descriptor.ImplementationType == implementationType),
            $"{implementationType.Name} must be registered once as {serviceType.Name}.");
}
