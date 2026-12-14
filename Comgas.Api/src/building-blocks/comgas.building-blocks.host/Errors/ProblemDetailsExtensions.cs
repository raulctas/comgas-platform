using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Comgas.BuildingBlocks.Host.Errors;

/// <summary>Todas las respuestas de error, también las del framework (validación, 404, 405, 401...), llevan code, traceId y título.</summary>
public static class ProblemDetailsExtensions
{
    public const string Code = "code";
    public const string TraceId = "traceId";
    public const string Details = "details";

    public static IServiceCollection AddComgasProblemDetails(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.AddProblemDetails(options => options.CustomizeProblemDetails = Customize);
    }

    /// <summary>El traceId es el identificador de correlación de la petición (cabecera X-Correlation-Id y logs).</summary>
    internal static void Customize(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        var status = problem.Status ?? context.HttpContext.Response.StatusCode;
        problem.Status = status;
        problem.Title = ProblemTitles.For(status, CultureInfo.CurrentUICulture);
        problem.Type = null;
        problem.Extensions[TraceId] = context.HttpContext.TraceIdentifier;
        problem.Extensions.TryAdd(Code, problem is HttpValidationProblemDetails ? ProblemCodes.ValidationFailed : ProblemCodes.ForStatus(status));
    }
}
