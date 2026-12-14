using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Comgas.BuildingBlocks.Host.Logging;

/// <summary>
/// Identificador de correlación de cada petición (OBS-02): el de la cabecera X-Correlation-Id si es válido o uno nuevo.
/// Va en la respuesta, en todos los logs de la petición y como traceId de los errores. Son 32 caracteres hexadecimales,
/// igual que la columna Correlation_Id.
/// </summary>
public sealed partial class CorrelationMiddleware(RequestDelegate next, ILogger<CorrelationMiddleware> logger)
{
    public const string HeaderName = "X-Correlation-Id";
    public const string LogProperty = "CorrelationId";

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        string incoming = context.Request.Headers[HeaderName].ToString();
        var correlationId = ValidCorrelationId().IsMatch(incoming) ? incoming.ToLowerInvariant() : Guid.NewGuid().ToString("N");

        context.TraceIdentifier = correlationId;
        context.Response.Headers[HeaderName] = correlationId;
        // Response.Clear() del manejo de errores borra las cabeceras: se vuelve a poner justo antes de enviarlas.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });
        using (logger.BeginScope(new Dictionary<string, object> { [LogProperty] = correlationId }))
        {
            await next(context);
        }
    }

    [GeneratedRegex("^[0-9a-fA-F]{32}$")]
    private static partial Regex ValidCorrelationId();
}
