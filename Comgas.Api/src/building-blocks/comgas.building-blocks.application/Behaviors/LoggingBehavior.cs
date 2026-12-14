using System.Diagnostics;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Comgas.BuildingBlocks.Application.Behaviors;

/// <summary>
/// Inicio, fin y duración de cada caso de uso (OBS-08). Solo registra el nombre del caso de uso, nunca su contenido,
/// para que no aparezcan datos personales en los logs.
/// </summary>
public sealed class LoggingBehavior(ILogger<LoggingBehavior> logger) : IPipelineBehavior
{
    private static readonly Action<ILogger, string, Exception?> Started = LoggerMessage.Define<string>(
        LogLevel.Information, new EventId(1, "UseCaseStarted"), "Use case {UseCase} started");

    private static readonly Action<ILogger, string, long, Exception?> Finished = LoggerMessage.Define<string, long>(
        LogLevel.Information, new EventId(2, "UseCaseFinished"), "Use case {UseCase} finished in {ElapsedMilliseconds} ms");

    private static readonly Action<ILogger, string, long, Exception?> Rejected = LoggerMessage.Define<string, long>(
        LogLevel.Warning, new EventId(3, "UseCaseRejected"), "Use case {UseCase} rejected after {ElapsedMilliseconds} ms");

    private static readonly Action<ILogger, string, long, Exception?> Failed = LoggerMessage.Define<string, long>(
        LogLevel.Error, new EventId(4, "UseCaseFailed"), "Use case {UseCase} failed after {ElapsedMilliseconds} ms");

    public async Task<object?> Handle(object request, Func<Task<object?>> nextStep, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(nextStep);

        var useCase = request.GetType().Name;
        var startedAt = Stopwatch.GetTimestamp();
        Started(logger, useCase, null);
        try
        {
            var result = await nextStep();
            Finished(logger, useCase, ElapsedMilliseconds(startedAt), null);
            return result;
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            Rejected(logger, useCase, ElapsedMilliseconds(startedAt), exception);
            throw;
        }
        catch (Exception exception)
        {
            Failed(logger, useCase, ElapsedMilliseconds(startedAt), exception);
            throw;
        }
    }

    /// <summary>Errores de negocio o de permisos: la API responde 4xx y no son fallos del sistema.</summary>
    private static bool IsExpected(Exception exception) =>
        exception is ComgasException or NotFoundException or ForbiddenException or ConcurrentUpdateException or UnauthenticatedException;

    private static long ElapsedMilliseconds(long startedAt) => (long)Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
}
