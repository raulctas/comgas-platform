using AutoFixture;
using AutoFixture.AutoMoq;
using Comgas.BuildingBlocks.Domain.Time;
using Moq;

namespace Comgas.BuildingBlocks.Testing;

/// <summary>
/// Base de todos los tests unitarios (TST-N01, TST-N02). El objeto bajo prueba se crea con AutoFixture la primera vez
/// que se usa Sut, y sus dependencias son los mismos mocks que devuelve GetMock.
/// </summary>
public abstract class ComgasTesterBase<TSut> : IDisposable
    where TSut : class
{
    private readonly Lazy<TSut> _sut;
    private readonly CancellationTokenSource _cancellationTokenSource = new();

    protected ComgasTesterBase()
    {
        Fixture = new Fixture().Customize(new AutoMoqCustomization());
        foreach (var behavior in Fixture.Behaviors.OfType<ThrowingRecursionBehavior>().ToList())
        {
            Fixture.Behaviors.Remove(behavior);
        }

        Fixture.Behaviors.Add(new OmitOnRecursionBehavior());

        var clock = GetMock<IDateTimeProvider>();
        clock.SetupGet(provider => provider.UtcNow).Returns(Now);
        clock.SetupGet(provider => provider.Today).Returns(DateOnly.FromDateTime(Now));
        clock.Setup(provider => provider.ToBusinessTime(It.IsAny<DateTime>())).Returns<DateTime>(utc => utc.AddHours(-5));
        clock.Setup(provider => provider.StartOfBusinessDay(It.IsAny<DateOnly>())).Returns<DateOnly>(day => day.ToDateTime(new TimeOnly(5, 0), DateTimeKind.Utc));

        _sut = new Lazy<TSut>(() => Fixture.Create<TSut>());
    }

    protected IFixture Fixture { get; }

    protected TSut Sut => _sut.Value;

    /// <summary>Hora fija de todos los tests; IDateTimeProvider ya la devuelve.</summary>
    protected DateTime Now { get; } = new(2026, 12, 14, 15, 30, 0, DateTimeKind.Utc);

    /// <summary>Un token real, para comprobar que se pasa a las dependencias (TST-N10).</summary>
    protected CancellationToken CancellationToken => _cancellationTokenSource.Token;

    /// <summary>El mismo mock que recibe el objeto bajo prueba.</summary>
    protected Mock<T> GetMock<T>()
        where T : class => Fixture.Freeze<Mock<T>>();

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _cancellationTokenSource.Dispose();
        }
    }
}
