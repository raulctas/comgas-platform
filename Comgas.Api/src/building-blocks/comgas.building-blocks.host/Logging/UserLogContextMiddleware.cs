using Comgas.BuildingBlocks.Application.Users;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Comgas.BuildingBlocks.Host.Logging;

/// <summary>Añade el identificador del usuario con sesión a los logs de la petición (OBS-09). Nunca su nombre ni su correo.</summary>
public sealed class UserLogContextMiddleware(RequestDelegate next, ILogger<UserLogContextMiddleware> logger)
{
    public const string LogProperty = "UserId";

    public async Task InvokeAsync(HttpContext context, IUserContextProvider user)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(user);
        if (user.UserId is not { } userId)
        {
            await next(context);
            return;
        }

        using (logger.BeginScope(new Dictionary<string, object> { [LogProperty] = userId }))
        {
            await next(context);
        }
    }
}
