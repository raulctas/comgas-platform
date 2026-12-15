using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Comgas.Application.Business.Accounts;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Users;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;

namespace Comgas.Host.Security;

/// <summary>Abre la sesión con la cookie de la API (claims: id, correo y rol; o TwoFactorSetupPending).</summary>
public sealed class CookieSessionManager(IHttpContextAccessor accessor, IServiceScopeFactory scopes) : ISessionManager
{
    private HttpContext Http => accessor.HttpContext ?? throw new InvalidOperationException("No HTTP request.");

    public Task SignIn(User user, bool setupOnly, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);
        var role = setupOnly ? AccountRoles.TwoFactorSetupPending : user.Role.ToUserRole().ToString();
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, role),
            ],
            CookieAuthenticationDefaults.AuthenticationScheme);
        return Http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    }

    public Task SignOut(CancellationToken cancellationToken) => Http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

    public async Task RevokeAll(Guid userId, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var sessions = scope.ServiceProvider.GetRequiredService<IUserSessionRepository>();
        foreach (var session in await sessions.GetOfUser(userId, cancellationToken))
        {
            session.Delete();
        }

        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().CommitAsync(cancellationToken);
    }
}

/// <summary>
/// Sesiones en servidor (UserSessions): la cookie solo lleva una clave aleatoria; el ticket va cifrado con Data
/// Protection. Caducidad deslizante de 30 min (8 h como máximo). Revocar = borrado lógico.
/// </summary>
public sealed class DatabaseTicketStore(IServiceScopeFactory scopes, IDataProtectionProvider protection, IDateTimeProvider clock) : ITicketStore
{
    public static readonly TimeSpan IdleTimeout = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan AbsoluteTimeout = TimeSpan.FromHours(8);

    private readonly IDataProtector _protector = protection.CreateProtector("Comgas.Sessions.v1");

    public async Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var userId = Guid.Parse(ticket.Principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var now = clock.UtcNow;
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IUserSessionRepository>()
            .Insert(UserSession.Open(userId, Hash(key), Protect(ticket), now, now.Add(IdleTimeout), now.Add(AbsoluteTimeout)));
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().CommitAsync(CancellationToken.None);
        return key;
    }

    public async Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        await using var scope = scopes.CreateAsyncScope();
        var session = await scope.ServiceProvider.GetRequiredService<IUserSessionRepository>().FindByKeyHash(Hash(key), CancellationToken.None);
        if (session is null)
        {
            return;
        }

        var now = clock.UtcNow;
        session.Renew(Protect(ticket), now, now.Add(IdleTimeout));
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().CommitAsync(CancellationToken.None);
    }

    public async Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        await using var scope = scopes.CreateAsyncScope();
        var session = await scope.ServiceProvider.GetRequiredService<IUserSessionRepository>().FindByKeyHash(Hash(key), CancellationToken.None);
        return session is not null && session.IsValid(clock.UtcNow)
            ? TicketSerializer.Default.Deserialize(_protector.Unprotect(session.TicketData))
            : null;
    }

    public async Task RemoveAsync(string key)
    {
        await using var scope = scopes.CreateAsyncScope();
        var session = await scope.ServiceProvider.GetRequiredService<IUserSessionRepository>().FindByKeyHash(Hash(key), CancellationToken.None);
        if (session is not null)
        {
            session.Delete();
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().CommitAsync(CancellationToken.None);
        }
    }

    private byte[] Protect(AuthenticationTicket ticket) => _protector.Protect(TicketSerializer.Default.Serialize(ticket));

    private static string Hash(string key) => Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(key)));
}

public static class SessionSecurityExtensions
{
    /// <summary>Sesiones en servidor para la cookie y el gestor de sesiones de los casos de uso.</summary>
    public static IServiceCollection AddComgasSessions(this IServiceCollection services)
    {
        services.AddSingleton<DatabaseTicketStore>();
        services.AddScoped<ISessionManager, CookieSessionManager>();
        services.AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
            .Configure<DatabaseTicketStore>((options, store) =>
            {
                options.SessionStore = store;
                options.ExpireTimeSpan = DatabaseTicketStore.IdleTimeout;
            });
        return services;
    }
}
