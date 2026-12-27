using Comgas.BuildingBlocks.Application.Users;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Comgas.BuildingBlocks.Host.Security;

public static class SecurityServiceCollectionExtensions
{
    public const string SessionCookieName = "comgas-session";
    public const string AntiforgeryCookieName = "comgas-xsrf";
    public const string AntiforgeryHeaderName = "X-XSRF-TOKEN";
    public const string CorsPolicyName = "Web";

    /// <summary>
    /// Sesión con cookie HttpOnly, Secure y SameSite=Strict (las sesiones de servidor llegan con F2-18). La API nunca
    /// redirige a una página de inicio de sesión: responde 401 o 403. Los controllers exigen sesión salvo [AllowAnonymous]
    /// (UseComgasApi); una ruta que no existe responde 404, no 401.
    /// Las cookies de sesión y anti-falsificación solo viajan por HTTPS, salvo con Security:AllowInsecureCookies (solo en
    /// el entorno local, que va por HTTP). Detrás de Nginx la petición cuenta como HTTPS por X-Forwarded-Proto.
    /// </summary>
    public static IServiceCollection AddComgasSecurity(this IServiceCollection services, IConfiguration? configuration = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        var securePolicy = CookieSecurePolicyFrom(configuration);

        services.AddHttpContextAccessor();
        services.AddScoped<IUserContextProvider, HttpUserContextProvider>();

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = SessionCookieName;
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = securePolicy;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.SlidingExpiration = true;
                options.Events.OnRedirectToLogin = context => Respond(context.Response, StatusCodes.Status401Unauthorized);
                options.Events.OnRedirectToAccessDenied = context => context.HttpContext.User.IsInRole(TwoFactorSetupPendingRole)
                    ? RespondTwoFactorSetupRequired(context.Response)
                    : Respond(context.Response, StatusCodes.Status403Forbidden);
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(AuthorizationPolicies.Customer, policy => policy.RequireRole(nameof(UserRole.Customer)))
            .AddPolicy(AuthorizationPolicies.Management, policy => policy.RequireRole(nameof(UserRole.Manager), nameof(UserRole.Administrator)))
            .AddPolicy(AuthorizationPolicies.OrderReading, policy => policy.RequireRole(nameof(UserRole.Manager), nameof(UserRole.Administrator), nameof(UserRole.AdministrativeDirector)))
            .AddPolicy(AuthorizationPolicies.Direction, policy => policy.RequireRole(nameof(UserRole.AdministrativeDirector), nameof(UserRole.Administrator)))
            .AddPolicy(AuthorizationPolicies.Administration, policy => policy.RequireRole(nameof(UserRole.Administrator)));

        services.AddAntiforgery(options =>
        {
            options.HeaderName = AntiforgeryHeaderName;
            options.Cookie.Name = AntiforgeryCookieName;
            options.Cookie.SecurePolicy = securePolicy;
            options.Cookie.SameSite = SameSiteMode.Strict;
        });

        return services;
    }

    /// <summary>Always salvo que Security:AllowInsecureCookies sea true (entorno local por HTTP).</summary>
    internal static CookieSecurePolicy CookieSecurePolicyFrom(IConfiguration? configuration) =>
        configuration?.GetValue<bool>("Security:AllowInsecureCookies") == true ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;

    /// <summary>Orígenes que pueden llamar a la API desde el navegador (Cors:AllowedOrigins). En producción la web va por el mismo dominio.</summary>
    public static IServiceCollection AddComgasCors(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        return services.AddCors(options => options.AddPolicy(CorsPolicyName, policy => policy
            .WithOrigins(origins)
            .AllowCredentials()
            .WithHeaders("Content-Type", "Accept-Language", AntiforgeryHeaderName, "Idempotency-Key", "X-Correlation-Id")
            .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
            .WithExposedHeaders("X-Correlation-Id", "Retry-After")));
    }

    /// <summary>Rol de la sesión limitada de un gestor que aún no ha activado el doble factor.</summary>
    public const string TwoFactorSetupPendingRole = "TwoFactorSetupPending";

    /// <summary>403 con código TwoFactorSetupRequired: la web lleva al gestor a configurar el doble factor.</summary>
    private static Task RespondTwoFactorSetupRequired(HttpResponse response)
    {
        response.StatusCode = StatusCodes.Status403Forbidden;
        response.ContentType = "application/problem+json";
        return response.WriteAsync("""{"type":"about:blank","title":"Two-factor setup required","status":403,"code":"TwoFactorSetupRequired"}""");
    }

    private static Task Respond(HttpResponse response, int statusCode)
    {
        response.StatusCode = statusCode;
        return Task.CompletedTask;
    }
}
