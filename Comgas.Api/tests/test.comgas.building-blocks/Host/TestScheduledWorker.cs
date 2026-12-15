using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Workers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Comgas.BuildingBlocks.Tests.Host;

[TestClass]
public sealed class TestScheduledWorker
{
    private readonly Mock<ICommandSender> _sender = new();
    private readonly RecordingLogger _logger = new();

    [TestMethod]
    public async Task RunOnceSendsTheCommandAndLogsTheSummary()
    {
        _sender.Setup(sender => sender.Send(It.IsAny<CountCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(new CountResult(3));
        using var worker = Worker(TimeSpan.FromHours(1));

        var succeeded = await worker.RunOnceAsync(CancellationToken.None);

        Assert.IsTrue(succeeded);
        _sender.Verify(sender => sender.Send(It.Is<CountCommand>(command => command.Value == 7), CancellationToken.None));
        StringAssert.Matches(_logger.Entries.Single(), new(@"^Information CountWorker finished in \d+ ms: CountResult \{ Sent = 3 \}$"));
        Assert.AreEqual(32, _logger.CorrelationIds.Single().Length);
    }

    [TestMethod]
    public async Task RunOnceLogsFailuresAndKeepsGoing()
    {
        _sender.Setup(sender => sender.Send(It.IsAny<CountCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("boom"));
        using var worker = Worker(TimeSpan.FromHours(1));

        var succeeded = await worker.RunOnceAsync(CancellationToken.None);

        Assert.IsFalse(succeeded);
        StringAssert.StartsWith(_logger.Entries.Single(), "Error CountWorker failed after");
        Assert.AreEqual("boom", _logger.Exceptions.Single()!.Message);
    }

    [TestMethod]
    public async Task RunOnceRethrowsWhenCancelled()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        _sender.Setup(sender => sender.Send(It.IsAny<CountCommand>(), cancellation.Token)).ThrowsAsync(new OperationCanceledException(cancellation.Token));
        using var worker = Worker(TimeSpan.FromHours(1));

        await Assert.ThrowsExceptionAsync<OperationCanceledException>(() => worker.RunOnceAsync(cancellation.Token));

        Assert.AreEqual(0, _logger.Entries.Count);
    }

    [TestMethod]
    public async Task WorkerRunsEveryIntervalUntilStopped()
    {
        var runs = 0;
        var secondRun = new TaskCompletionSource();
        _sender.Setup(sender => sender.Send(It.IsAny<CountCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                if (++runs == 2)
                {
                    secondRun.TrySetResult();
                }

                return new CountResult(runs);
            });
        using var worker = Worker(TimeSpan.FromMilliseconds(10));

        await worker.StartAsync(CancellationToken.None);
        await secondRun.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await worker.StopAsync(CancellationToken.None);

        Assert.IsTrue(runs >= 2);
    }

    private CountWorker Worker(TimeSpan interval)
    {
        var services = new ServiceCollection().AddSingleton(_sender.Object).BuildServiceProvider();
        return new CountWorker(services.GetRequiredService<IServiceScopeFactory>(), _logger, interval);
    }

    private sealed record CountCommand(int Value) : Command<CountResult>;

    private sealed record CountResult(int Sent);

    private sealed class CountWorker(IServiceScopeFactory scopes, ILogger logger, TimeSpan interval)
        : ScheduledWorker<CountCommand, CountResult>(scopes, logger)
    {
        protected override TimeSpan Interval => interval;

        protected override CountCommand CreateCommand() => new(7);
    }

    private sealed class RecordingLogger : ILogger
    {
        public List<string> Entries { get; } = [];

        public List<Exception?> Exceptions { get; } = [];

        public List<string> CorrelationIds { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            if (state is IReadOnlyDictionary<string, object> values)
            {
                CorrelationIds.Add((string)values["CorrelationId"]);
            }

            return null;
        }

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            lock (Entries)
            {
                Entries.Add($"{logLevel} {formatter(state, exception)}");
                Exceptions.Add(exception);
            }
        }
    }
}
