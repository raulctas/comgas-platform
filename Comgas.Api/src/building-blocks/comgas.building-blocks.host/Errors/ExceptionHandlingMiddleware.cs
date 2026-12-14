using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Comgas.BuildingBlocks.Host.Errors;

/// <summary>
/// Convierte las excepciones en Problem Details con "code" y "traceId" (API-16, API-17). Los errores conocidos (4xx) ya
/// los registra LoggingBehavior; aquí solo se registran los desconocidos, que responden 500 sin detalles.
/// </summary>
public sealed class ExceptionHandlingMiddleware(RequestDelegate next, IProblemDetailsService problemDetails, ILogger<ExceptionHandlingMiddleware> logger)
{
    private static readonly Action<ILogger, string, Exception?> Unhandled = LoggerMessage.Define<string>(
        LogLevel.Error, new EventId(10, "UnhandledException"), "Unhandled exception in {RequestPath}");

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        try
        {
            await next(context);
        }
        catch (Exception exception) when (!context.Response.HasStarted && !context.RequestAborted.IsCancellationRequested)
        {
            var mapping = ExceptionProblemMapping.For(exception);
            if (mapping is null)
            {
                Unhandled(logger, context.Request.Path, exception);
                mapping = new ProblemMapping(StatusCodes.Status500InternalServerError, ProblemCodes.InternalError);
            }

            context.Response.Clear();
            context.Response.StatusCode = mapping.StatusCode;
            var problem = new ProblemDetails { Status = mapping.StatusCode, Detail = mapping.Detail };
            problem.Extensions[ProblemDetailsExtensions.Code] = mapping.Code;
            if (mapping.Details is not null)
            {
                problem.Extensions[ProblemDetailsExtensions.Details] = mapping.Details;
            }

            await problemDetails.WriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem, Exception = exception });
        }
    }
}
