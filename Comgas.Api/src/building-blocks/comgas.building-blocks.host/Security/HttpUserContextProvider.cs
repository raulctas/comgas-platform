using System.Security.Claims;
using Comgas.BuildingBlocks.Application.Users;
using Microsoft.AspNetCore.Http;

namespace Comgas.BuildingBlocks.Host.Security;

/// <summary>El usuario de la sesión de la petición: su Id (NameIdentifier) y su rol (Role).</summary>
public sealed class HttpUserContextProvider(IHttpContextAccessor accessor) : IUserContextProvider
{
    private ClaimsPrincipal? Principal =>
        accessor.HttpContext?.User is { Identity.IsAuthenticated: true } user ? user : null;

    public Guid? UserId => Guid.TryParse(Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public UserRole? Role => Enum.TryParse<UserRole>(Principal?.FindFirstValue(ClaimTypes.Role), out var role) ? role : null;

    public bool IsAuthenticated => Principal is not null;

    public Guid GetRequiredUserId() => UserId ?? throw new UnauthenticatedException();
}
