using System.Globalization;
using System.Threading.RateLimiting;
using Comgas.BuildingBlocks.Host.Errors;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Comgas.BuildingBlocks.Host.RateLimiting;

/// <summary>Límites por IP y minuto (RateLimiting:SessionsPermitLimit y RateLimiting:PublicFormsPermitLimit).</summary>
public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    /// <summary>Inicio de sesión: frena a quien prueba contraseñas en muchas cuentas (cada cuenta se bloquea además por su lado).</summary>
    public int SessionsPermitLimit { get; set; } = 10;

    /// <summary>Los demás formularios: alta, contraseñas, confirmación del correo, compra y pago.</summary>
    public int PublicFormsPermitLimit { get; set; } = 20;

    public int WindowSeconds { get; set; } = 60;

    /// <summary>Quejas y sugerencias, por hora: cada una envía correos. En Cuba, muchas personas comparten la misma IP.</summary>
    public int PublicMessagesPermitLimit { get; set; } = 10;
}

/// <summary>Nombres de las políticas de [EnableRateLimiting].</summary>
public static class RateLimitPolicies
{
    public const string Sessions = nameof(Sessions);
    public const string PublicForms = nameof(PublicForms);
    public const string PublicMessages = nameof(PublicMessages);
}

public static class RateLimitingServiceCollectionExtensions
{
    /// <summary>Al pasar del límite, 429 con Retry-After y Problem Details (code TooManyRequests).</summary>
    public static IServiceCollection AddComgasRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var settings = configuration.GetSection(RateLimitingOptions.SectionName).Get<RateLimitingOptions>() ?? new RateLimitingOptions();
        return services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(RateLimitPolicies.Sessions, context => PerClient(context, settings.SessionsPermitLimit, settings.WindowSeconds));
            options.AddPolicy(RateLimitPolicies.PublicForms, context => PerClient(context, settings.PublicFormsPermitLimit, settings.WindowSeconds));
            options.AddPolicy(RateLimitPolicies.PublicMessages, context => PerClient(context, settings.PublicMessagesPermitLimit, 3600));
            options.OnRejected = async (context, cancellationToken) =>
            {
                _ = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter);
                var seconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
                context.HttpContext.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
                var problemDetails = context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
                await problemDetails.WriteAsync(new ProblemDetailsContext
                {
                    HttpContext = context.HttpContext,
                    ProblemDetails = new ProblemDetails { Status = StatusCodes.Status429TooManyRequests },
                });
            };
        });
    }

    /// <summary>Clave de cada cliente: su IP (detrás de Nginx, la de X-Forwarded-For).</summary>
    internal static string ClientKey(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static RateLimitPartition<string> PerClient(HttpContext context, int permitLimit, int windowSeconds) =>
        RateLimitPartition.GetFixedWindowLimiter(ClientKey(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.FromSeconds(windowSeconds),
            QueueLimit = 0,
        });
}
