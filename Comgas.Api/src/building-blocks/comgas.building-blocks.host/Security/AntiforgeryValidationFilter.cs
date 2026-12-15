using Comgas.BuildingBlocks.Host.Errors;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Comgas.BuildingBlocks.Host.Security;

/// <summary>
/// Toda petición que cambia datos (POST, PUT, PATCH, DELETE) lleva el token de GET ~/antiforgery-token en X-XSRF-TOKEN.
/// Sin él, 400 con code AntiforgeryTokenInvalid. Las llamadas de servidor a servidor (la notificación de la pasarela)
/// lo desactivan con [IgnoreAntiforgeryToken].
/// </summary>
public sealed class AntiforgeryValidationFilter : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var httpContext = context.HttpContext;
        if (HttpMethods.IsGet(httpContext.Request.Method) ||
            HttpMethods.IsHead(httpContext.Request.Method) ||
            HttpMethods.IsOptions(httpContext.Request.Method) ||
            context.ActionDescriptor.EndpointMetadata.OfType<IgnoreAntiforgeryTokenAttribute>().Any())
        {
            return;
        }

        var antiforgery = httpContext.RequestServices.GetRequiredService<IAntiforgery>();
        if (!await antiforgery.IsRequestValidAsync(httpContext))
        {
            var problem = httpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>()
                .CreateProblemDetails(httpContext, StatusCodes.Status400BadRequest);
            problem.Extensions[ProblemDetailsExtensions.Code] = ProblemCodes.AntiforgeryTokenInvalid;
            context.Result = new ObjectResult(problem) { StatusCode = StatusCodes.Status400BadRequest };
        }
    }
}
