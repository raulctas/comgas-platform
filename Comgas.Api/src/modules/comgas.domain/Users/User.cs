using System.Security.Cryptography;
using System.Text;
using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;

namespace Comgas.Domain.Users;

/// <summary>Rol de la cuenta: uno por usuario.</summary>
public enum AccountRole : byte
{
    Customer = 1,
    Manager = 2,
    Administrator = 3,
}

/// <summary>
/// Usuario del panel (gestor o administrador) o cuenta opcional del pagador. La contraseña y los tokens solo como hash;
/// el secreto del doble factor, cifrado. Tras 5 intentos fallidos seguidos se bloquea 15 minutos.
/// </summary>
public sealed class User : AggregateRoot, IHasRowVersion
{
    public const int EmailMaxLength = 254;
    public const int FullNameMaxLength = 200;
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    /// <summary>Para EF Core.</summary>
    private User()
    {
        Email = FullName = LanguageCode = string.Empty;
    }

    public string Email { get; private set; }

    public bool IsEmailConfirmed { get; private set; }

    public string? PasswordHash { get; private set; }

    public string FullName { get; private set; }

    public AccountRole Role { get; private set; }

    public string? TwoFactorSecretProtected { get; private set; }

    public bool IsTwoFactorEnabled { get; private set; }

    /// <summary>Último paso TOTP aceptado: un código no se puede usar dos veces.</summary>
    public long? TwoFactorLastStep { get; private set; }

    public string LanguageCode { get; private set; }

    public bool IsActive { get; private set; }

    public int FailedLoginAttempts { get; private set; }

    public DateTime? LockedUntil { get; private set; }

    public DateTime? LastLoginAt { get; private set; }

    public string? PasswordTokenHash { get; private set; }

    public DateTime? PasswordTokenExpiresAt { get; private set; }

    public int RowVersion { get; private set; }

    public bool IsStaff => Role == AccountRole.Manager || Role == AccountRole.Administrator;

    /// <summary>
    /// Solo los administradores están obligados a usar el doble factor. Gestores y clientes pueden activarlo si quieren;
    /// si lo tienen activado, se les pide el código igual que a un administrador.
    /// </summary>
    public bool RequiresTwoFactor => Role == AccountRole.Administrator;

    public static string NormalizeEmail(string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        return email.Trim().ToLowerInvariant();
    }

    /// <summary>Gestor o administrador invitado: sin contraseña hasta que use el enlace de la invitación.</summary>
    public static User InviteStaff(string email, string fullName, AccountRole role, string languageCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        if (role == AccountRole.Customer)
        {
            throw new ArgumentOutOfRangeException(nameof(role), "Staff members are managers or administrators.");
        }

        return new User
        {
            Email = NormalizeEmail(email),
            FullName = fullName.Trim(),
            Role = role,
            LanguageCode = languageCode,
            IsActive = true,
        };
    }

    public bool IsLockedOut(DateTime now) => LockedUntil > now;

    public void RegisterFailedLogin(DateTime now)
    {
        FailedLoginAttempts++;
        if (FailedLoginAttempts >= MaxFailedAttempts)
        {
            LockedUntil = now.Add(LockoutDuration);
            FailedLoginAttempts = 0;
        }
    }

    public void RegisterSuccessfulLogin(DateTime now)
    {
        FailedLoginAttempts = 0;
        LockedUntil = null;
        LastLoginAt = now;
    }

    /// <summary>Token de un solo uso para crear o restablecer la contraseña; devuelve el valor en claro (va en el enlace).</summary>
    public string IssuePasswordToken(DateTime expiresAt)
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        PasswordTokenHash = Hash(token);
        PasswordTokenExpiresAt = expiresAt;
        return token;
    }

    /// <summary>Cambia la contraseña con el token del enlace; confirma el correo (el enlace llegó a él) y desbloquea.</summary>
    public void ResetPassword(string token, string passwordHash, DateTime now)
    {
        if (PasswordTokenHash is null || PasswordTokenExpiresAt.GetValueOrDefault() <= now || !CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(PasswordTokenHash), Encoding.ASCII.GetBytes(Hash(token ?? string.Empty))))
        {
            throw new ComgasException(ComgasErrors.InvalidToken, "The link is not valid or has expired.");
        }

        ChangePassword(passwordHash);
        IsEmailConfirmed = true;
        PasswordTokenHash = null;
        PasswordTokenExpiresAt = null;
        FailedLoginAttempts = 0;
        LockedUntil = null;
    }

    public void ChangePassword(string passwordHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);
        PasswordHash = passwordHash;
    }

    /// <summary>Guarda la clave nueva del doble factor (aún sin activar). Si ya estaba activo hay que desactivarlo antes.</summary>
    public void StartTwoFactorSetup(string protectedSecret)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(protectedSecret);
        if (IsTwoFactorEnabled)
        {
            throw new ConflictException(ComgasErrors.TwoFactorAlreadyEnabled, "Two-factor authentication is already enabled.");
        }

        TwoFactorSecretProtected = protectedSecret;
    }

    public void EnableTwoFactor(long step)
    {
        if (TwoFactorSecretProtected is null)
        {
            throw new ConflictException(ComgasErrors.TwoFactorSetupRequired, "Request a two-factor key first.");
        }

        IsTwoFactorEnabled = true;
        TwoFactorLastStep = step;
    }

    /// <summary>Acepta el paso TOTP si es posterior al último usado (evita reutilizar un código).</summary>
    public bool UseTwoFactorStep(long step)
    {
        if (TwoFactorLastStep >= step)
        {
            return false;
        }

        TwoFactorLastStep = step;
        return true;
    }

    public void Deactivate() => IsActive = false;

    public void ChangeRole(AccountRole role)
    {
        if (!IsStaff || role == AccountRole.Customer)
        {
            throw new ArgumentOutOfRangeException(nameof(role), "Only staff roles change.");
        }

        Role = role;
    }

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}

/// <summary>Sesión de la cookie guardada en servidor (ITicketStore): revocarla es borrarla lógicamente.</summary>
public sealed class UserSession : AggregateRoot
{
    /// <summary>Para EF Core.</summary>
    private UserSession()
    {
        SessionKeyHash = string.Empty;
        TicketData = [];
    }

    public Guid UserId { get; private set; }

    public string SessionKeyHash { get; private set; }

    public byte[] TicketData { get; private set; }

    public DateTime LastActivityAt { get; private set; }

    public DateTime ExpiresAt { get; private set; }

    public DateTime AbsoluteExpiresAt { get; private set; }

    public static UserSession Open(Guid userId, string sessionKeyHash, byte[] ticketData, DateTime now, DateTime expiresAt, DateTime absoluteExpiresAt) =>
        new()
        {
            UserId = userId,
            SessionKeyHash = sessionKeyHash,
            TicketData = ticketData,
            LastActivityAt = now,
            ExpiresAt = expiresAt,
            AbsoluteExpiresAt = absoluteExpiresAt,
        };

    public bool IsValid(DateTime now) => ExpiresAt > now && AbsoluteExpiresAt > now;

    public void Renew(byte[] ticketData, DateTime now, DateTime expiresAt)
    {
        TicketData = ticketData;
        LastActivityAt = now;
        ExpiresAt = expiresAt < AbsoluteExpiresAt ? expiresAt : AbsoluteExpiresAt;
    }
}

public interface IUserRepository : IRepository<User>
{
    Task<User?> FindByEmail(string email, CancellationToken cancellationToken);

    Task<bool> AnyAdministrator(CancellationToken cancellationToken);
}

public interface IUserSessionRepository : IRepository<UserSession>
{
    Task<UserSession?> FindByKeyHash(string sessionKeyHash, CancellationToken cancellationToken);

    Task<IReadOnlyList<UserSession>> GetOfUser(Guid userId, CancellationToken cancellationToken);
}
