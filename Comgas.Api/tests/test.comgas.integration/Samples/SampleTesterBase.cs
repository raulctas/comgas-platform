using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Events;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Testing;
using Comgas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Comgas.Integration.Tests.Samples;

/// <summary>Tests de las clases base de persistencia contra la base de datos comgas_samples, creada una vez con EnsureCreated.</summary>
public abstract class SampleTesterBase : IntegrationTesterBase
{
    private static readonly SemaphoreSlim CreateDatabaseLock = new(1, 1);
    private static bool _databaseCreated;

    protected static readonly DateTime Now = new(2026, 12, 14, 15, 30, 0, DateTimeKind.Utc);

    protected Guid UserId { get; } = Guid.CreateVersion7();

    /// <summary>Los eventos que ha recibido el despachador, con si eran eager y el estado de los pedidos en ese momento.</summary>
    internal List<(IDomainEvent Event, bool Eager, EntityState[] OrderStates)> DispatchedEvents { get; } = [];

    /// <summary>Lo que hace el despachador con los eventos no eager (por ejemplo, dejar algo en la base de datos).</summary>
    internal Func<SampleContext, IDomainEvent, Task>? OnLateEvent { get; set; }

    [TestInitialize]
    public async Task CreateDatabase()
    {
        await CreateDatabaseLock.WaitAsync(CancellationToken);
        try
        {
            if (!_databaseCreated)
            {
                await using var context = NewContext();
                await context.Database.EnsureDeletedAsync(CancellationToken);
                await context.Database.EnsureCreatedAsync(CancellationToken);
                _databaseCreated = true;
            }
        }
        finally
        {
            CreateDatabaseLock.Release();
        }
    }

    internal static SampleContext NewContext()
    {
        var options = new DbContextOptionsBuilder<SampleContext>();
        options.UseComgasMySql(ConnectionString("comgas_samples"));
        return new SampleContext(options.Options);
    }

    internal UnitOfWork NewUnitOfWork(SampleContext context)
    {
        var clock = new Mock<IDateTimeProvider>();
        clock.SetupGet(provider => provider.UtcNow).Returns(Now);

        var user = new Mock<IUserContextProvider>();
        user.SetupGet(provider => provider.UserId).Returns(UserId);

        var dispatcher = new Mock<IDomainEventDispatcher>();
        dispatcher
            .Setup(target => target.Dispatch(It.IsAny<IReadOnlyList<IDomainEvent>>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .Returns<IReadOnlyList<IDomainEvent>, bool, CancellationToken>(async (events, eager, _) =>
            {
                foreach (var domainEvent in events)
                {
                    var orderStates = context.ChangeTracker.Entries<SampleOrder>().Select(entry => entry.State).ToArray();
                    DispatchedEvents.Add((domainEvent, eager, orderStates));
                    if (!eager && OnLateEvent is not null)
                    {
                        await OnLateEvent(context, domainEvent);
                    }
                }
            });

        return new UnitOfWork(context, clock.Object, user.Object, dispatcher.Object);
    }

    internal static string UniqueCode() => $"C{Guid.NewGuid():N}"[..20];
}
