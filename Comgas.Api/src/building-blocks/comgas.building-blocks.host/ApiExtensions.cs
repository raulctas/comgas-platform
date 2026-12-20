using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Comgas.BuildingBlocks.Host.Errors;
using Comgas.BuildingBlocks.Host.Logging;
using Comgas.BuildingBlocks.Host.RateLimiting;
using Comgas.BuildingBlocks.Host.Security;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Comgas.BuildingBlocks.Host;

/// <summary>Lo común de la API: errores, JSON, seguridad, CORS, límites, idiomas y salud. Program.cs solo añade lo suyo.</summary>
public static class ApiExtensions
{
    public const string HealthPath = "/health";
    public const string AntiforgeryTokenPath = "/antiforgery-token";

    /// <summary>Idiomas de la API: español (por defecto) e inglés.</summary>
    public static readonly CultureInfo[] SupportedCultures = [new("es"), new("en")];

    public static IServiceCollection AddComgasApi(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddControllers(options => options.Filters.Add(new AntiforgeryValidationFilter()))
            .AddJsonOptions(options => ConfigureJson(options.JsonSerializerOptions));
        services.ConfigureHttpJsonOptions(options => ConfigureJson(options.SerializerOptions));
        services.AddComgasProblemDetails();
        services.AddComgasSecurity(configuration);
        services.AddComgasCors(configuration);
        services.AddComgasRateLimiting(configuration);
        services.AddHealthChecks();
        services.Configure<ForwardedHeadersOptions>(options =>
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);
        return services;
    }

    /// <summary>
    /// El orden importa: cabeceras de Nginx, correlación, errores, idioma, CORS, sesión, logs con usuario, permisos y límites.
    /// <paramref name="requestLogging"/> añade el registro de peticiones (Serilog) ya con la correlación.
    /// </summary>
    public static WebApplication UseComgasApi(this WebApplication app, Action<IApplicationBuilder>? requestLogging = null)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.UseForwardedHeaders();
        app.UseMiddleware<CorrelationMiddleware>();
        requestLogging?.Invoke(app);
        app.UseMiddleware<ExceptionHandlingMiddleware>();
        app.UseStatusCodePages();
        app.UseRequestLocalization(LocalizationOptions());
        app.UseCors(SecurityServiceCollectionExtensions.CorsPolicyName);
        app.UseAuthentication();
        app.UseMiddleware<UserLogContextMiddleware>();
        app.UseAuthorization();
        app.UseRateLimiter();

        app.MapControllers().RequireAuthorization();
        app.MapHealthChecks(HealthPath, new HealthCheckOptions { ResponseWriter = WriteHealth }).AllowAnonymous();
        app.MapGet(AntiforgeryTokenPath, (IAntiforgery antiforgery, HttpContext context) =>
            Results.Ok(new AntiforgeryTokenResponse(antiforgery.GetAndStoreTokens(context).RequestToken!))).AllowAnonymous();
        return app;
    }

    /// <summary>camelCase, enums como texto e instantes con Z (API-11).</summary>
    internal static void ConfigureJson(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.Converters.Add(new JsonStringEnumConverter());
    }

    /// <summary>?lng=en o Accept-Language; si no, español.</summary>
    internal static RequestLocalizationOptions LocalizationOptions()
    {
        var options = new RequestLocalizationOptions
        {
            DefaultRequestCulture = new RequestCulture("es"),
            SupportedCultures = SupportedCultures,
            SupportedUICultures = SupportedCultures,
        };
        options.RequestCultureProviders =
        [
            new QueryStringRequestCultureProvider { QueryStringKey = "lng", UIQueryStringKey = "lng" },
            new AcceptLanguageHeaderRequestCultureProvider(),
        ];
        return options;
    }

    /// <summary>{"status":"Healthy","checks":{"database":"Healthy"}}, sin detalles internos.</summary>
    private static Task WriteHealth(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";
        var body = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.ToDictionary(entry => entry.Key, entry => entry.Value.Status.ToString()),
        };
        return context.Response.WriteAsync(JsonSerializer.Serialize(body));
    }
}

/// <param name="Token">Va en la cabecera X-XSRF-TOKEN de cada petición que cambia datos.</param>
public sealed record AntiforgeryTokenResponse(string Token);
