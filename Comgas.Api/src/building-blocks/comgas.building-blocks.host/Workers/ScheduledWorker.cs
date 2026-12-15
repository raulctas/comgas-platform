using System.Diagnostics;
using System.Globalization;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Comgas.BuildingBlocks.Host.Workers;

/// <summary>
/// Proceso en segundo plano que envía un command cada cierto tiempo. Cada ejecución tiene su propio ámbito de
/// dependencias y su CorrelationId, y deja en el log su resumen (OBS-06). Un fallo se registra y el worker sigue.
/// </summary>
public abstract class ScheduledWorker<TCommand, TResult>(IServiceScopeFactory scopes, ILogger logger) : BackgroundService
    where TCommand : ICommand<TResult>
{
    private static readonly Action<ILogger, string, long, string, Exception?> Finished = LoggerMessage.Define<string, long, string>(
        LogLevel.Information, new EventId(1, nameof(Finished)), "{Worker} finished in {ElapsedMilliseconds} ms: {Summary}");

    private static readonly Action<ILogger, string, long, Exception?> Failed = LoggerMessage.Define<string, long>(
        LogLevel.Error, new EventId(2, nameof(Failed)), "{Worker} failed after {ElapsedMilliseconds} ms");

    /// <summary>Espera entre el final de una ejecución y el principio de la siguiente.</summary>
    protected abstract TimeSpan Interval { get; }

    protected abstract TCommand CreateCommand();

    /// <summary>Una ejecución. Devuelve false si ha fallado.</summary>
    public async Task<bool> RunOnceAsync(CancellationToken cancellationToken)
    {
        var name = GetType().Name;
        var stopwatch = Stopwatch.StartNew();
        using var correlation = logger.BeginScope(new Dictionary<string, object> { [CorrelationMiddleware.LogProperty] = Guid.NewGuid().ToString("N") });
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var result = await scope.ServiceProvider.GetRequiredService<ICommandSender>().Send(CreateCommand(), cancellationToken);
            Finished(logger, name, stopwatch.ElapsedMilliseconds, string.Create(CultureInfo.InvariantCulture, $"{result}"), null);
            return true;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            Failed(logger, name, stopwatch.ElapsedMilliseconds, exception);
            return false;
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (true)
            {
                await RunOnceAsync(stoppingToken);
                await Task.Delay(Interval, stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // El host se está parando.
        }
    }
}
