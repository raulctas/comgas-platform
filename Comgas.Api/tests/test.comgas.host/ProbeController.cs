using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Host.RateLimiting;
using Comgas.BuildingBlocks.Host.Security;
using Comgas.Domain.Users;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Comgas.Host.Tests;

public enum ProbeColor
{
    Red,
    LightBlue,
}

public sealed record ProbeRequest([Required, StringLength(20)] string Name, [Range(1, 10)] int Quantity, ProbeColor Color);

public sealed record ProbeResponse(string Name, ProbeColor Color, DateTime ReceivedAt);

/// <summary>Endpoints solo para tests: lanzan cada tipo de error, abren sesión con un rol y prueban las políticas.</summary>
[ApiController]
[Route("probe")]
public sealed class ProbeController(IUserContextProvider user) : ControllerBase
{
    [HttpGet("errors/{kind}")]
    [AllowAnonymous]
    public IActionResult Fail(string kind) =>
        kind switch
        {
            "business" => throw new ComgasException(new ComgasErrorType("CylinderLimitExceeded"), "Too many cylinders.", new Dictionary<string, object?> { ["max"] = 2 }),
            "not-found" => throw new NotFoundException("Order", "CG1234"),
            "forbidden" => throw new ForbiddenException(),
            "unauthenticated" => throw new UnauthenticatedException(),
            "conflict" => throw new ConcurrentUpdateException("Order", 1),
            "duplicated" => throw new DuplicateEntryException("Contract"),
            _ => throw new InvalidOperationException("Secret connection string: Password=root"),
        };

    [HttpPost("echo")]
    [AllowAnonymous]
    public ProbeResponse Echo(ProbeRequest request) => new(request.Name, request.Color, new DateTime(2026, 12, 15, 9, 0, 0, DateTimeKind.Utc));

    [HttpGet("sign-in/{role}")]
    [AllowAnonymous]
    public async Task<IActionResult> SignIn(UserRole role, [FromQuery] Guid? pickupPointId, [FromServices] IUserRepository users, [FromServices] IUnitOfWork unitOfWork)
    {
        // Las sesiones van a UserSessions, con FK a Users: hace falta un usuario de verdad. El rol sale del claim, no
        // del usuario (aún no se pueden crear clientes).
        var standIn = Comgas.Domain.Users.User.InviteStaff($"probe-{Guid.CreateVersion7():N}@example.com", "Probe", AccountRole.Manager, "es");
        if (pickupPointId is { } point)
        {
            standIn.AssignToPickupPoint(point);
        }

        users.Insert(standIn);
        await unitOfWork.CommitAsync(HttpContext.RequestAborted);
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, standIn.Id.ToString()), new Claim(ClaimTypes.Role, role.ToString())],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
        return NoContent();
    }

    [HttpGet("me")]
    public object Me() => new { user.UserId, user.Role, user.IsAuthenticated };

    [HttpGet("customer")]
    [Authorize(Policy = AuthorizationPolicies.Customer)]
    public IActionResult CustomerArea() => NoContent();

    [HttpGet("management")]
    [Authorize(Policy = AuthorizationPolicies.Management)]
    public IActionResult ManagementArea() => NoContent();

    [HttpGet("administration")]
    [Authorize(Policy = AuthorizationPolicies.Administration)]
    public IActionResult AdministrationArea() => NoContent();

    [HttpGet("limited")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Sessions)]
    public IActionResult Limited() => NoContent();

    [HttpGet("open")]
    [HttpHead("open")]
    [HttpOptions("open")]
    [AllowAnonymous]
    public IActionResult Open() => NoContent();

    [HttpPost("notification")]
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    public IActionResult Notification() => NoContent();
}
