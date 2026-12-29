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

    /// <summary>Gerencia comercial: cupos y ventas por punto, y los pedidos solo para consultarlos.</summary>
    AdministrativeDirector = 4,
}

/// <summary>
/// Usuario del panel (gestor o administrador) o cuenta opcional del pagador. La contraseña y los tokens solo como hash;
/// el secreto del doble factor, cifrado. Tras 5 intentos fallidos seguidos se bloquea 15 minutos.
/// </summary>
public sealed class User : AggregateRoot, IHasRowVersion
{
    public const int EmailMaxLength = 254;
    public const int FullNameMaxLength = 200;
    public const int PhoneMaxLength = 30;
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private readonly List<ManagerPickupPoint> _pickupPoints = [];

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

    /// <summary>Teléfono de contacto del cliente (opcional).</summary>
    public string? Phone { get; private set; }

    /// <summary>País del cliente (ISO 3166-1 alfa-2); el personal no lo tiene.</summary>
    public string? CountryId { get; private set; }

    public DateTime? TermsAcceptedAt { get; private set; }

    public string? TermsVersion { get; private set; }

    public string? EmailTokenHash { get; private set; }

    public DateTime? EmailTokenExpiresAt { get; private set; }

    public int RowVersion { get; private set; }

    /// <summary>Invitado que todavía no ha creado su contraseña.</summary>
    public bool IsInvitationPending => PasswordHash is null;

    /// <summary>Los puntos de entrega de un gestor: solo ve sus pedidos. Vacío en los demás, y en un gestor al que no se le han puesto todavía.</summary>
    public IReadOnlyList<Guid> PickupPointIds => [.. _pickupPoints.Where(point => !point.Deleted).Select(point => point.PickupPointId)];

    public bool IsStaff => Role != AccountRole.Customer;

    /// <summary>
    /// Si el doble factor es obligatorio para los administradores (Accounts:AdministratorsRequireTwoFactor), un
    /// administrador sin activarlo solo puede configurarlo. Quien lo tenga activado da el código al entrar, sea cual sea su rol.
    /// </summary>
    public bool MustSetUpTwoFactor(bool administratorsRequireTwoFactor) =>
        administratorsRequireTwoFactor && Role == AccountRole.Administrator && !IsTwoFactorEnabled;

    public static string NormalizeEmail(string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        return email.Trim().ToLowerInvariant();
    }

    /// <summary>Alguien del equipo, invitado: sin contraseña hasta que use el enlace de la invitación.</summary>
    public static User InviteStaff(string email, string fullName, AccountRole role, string languageCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        if (role == AccountRole.Customer)
        {
            throw new ArgumentOutOfRangeException(nameof(role), "Customers are not staff members.");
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

    /// <summary>Cliente que se registra en la web: entra ya con su contraseña, pero con el correo sin confirmar.</summary>
    public static User RegisterCustomer(
        string email,
        string fullName,
        string passwordHash,
        string? phone,
        string countryId,
        string languageCode,
        string termsVersion,
        DateTime now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(countryId);
        var user = new User
        {
            Email = NormalizeEmail(email),
            FullName = fullName.Trim(),
            Role = AccountRole.Customer,
            Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim(),
            CountryId = countryId.Trim().ToUpperInvariant(),
            LanguageCode = languageCode,
            TermsAcceptedAt = now,
            TermsVersion = termsVersion,
            IsActive = true,
        };
        user.ChangePassword(passwordHash);
        return user;
    }

    /// <summary>
    /// Cliente que da de alta un administrador: sin contraseña hasta que use el enlace de la invitación, que además
    /// confirma su correo. Las condiciones las acepta al comprar.
    /// </summary>
    public static User InviteCustomer(string email, string fullName, string? phone, string countryId, string languageCode)
    {
        var user = new User { Email = NormalizeEmail(email), Role = AccountRole.Customer, IsActive = true };
        user.UpdateProfile(fullName, phone, countryId, languageCode);
        return user;
    }

    /// <summary>El cliente corrige sus datos. El correo no cambia: es con lo que entra y está confirmado.</summary>
    public void UpdateProfile(string fullName, string? phone, string countryId, string languageCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(countryId);
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);
        FullName = fullName.Trim();
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        CountryId = countryId.Trim().ToUpperInvariant();
        LanguageCode = languageCode;
    }

    /// <summary>Alguien del equipo corrige sus propios datos: su nombre y su idioma.</summary>
    public void UpdateStaffProfile(string fullName, string languageCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);
        Rename(fullName);
        LanguageCode = languageCode;
    }

    /// <summary>Token de un solo uso para confirmar el correo; devuelve el valor en claro (va en el enlace).</summary>
    public string IssueEmailConfirmationToken(DateTime expiresAt)
    {
        if (IsEmailConfirmed)
        {
            throw new ComgasException(ComgasErrors.EmailAlreadyConfirmed, "The email is already confirmed.");
        }

        var token = NewToken();
        EmailTokenHash = Hash(token);
        EmailTokenExpiresAt = expiresAt;
        return token;
    }

    /// <summary>Confirma el correo con el token del enlace.</summary>
    public void ConfirmEmail(string token, DateTime now)
    {
        if (EmailTokenHash is null || EmailTokenExpiresAt.GetValueOrDefault() <= now || !Matches(EmailTokenHash, token))
        {
            throw new ComgasException(ComgasErrors.InvalidToken, "The link is not valid or has expired.");
        }

        MarkEmailConfirmed();
    }

    /// <summary>Confirma el correo sin enlace (lo hace un administrador desde el servidor mientras no haya correo).</summary>
    public void MarkEmailConfirmed()
    {
        IsEmailConfirmed = true;
        EmailTokenHash = null;
        EmailTokenExpiresAt = null;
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
        var token = NewToken();
        PasswordTokenHash = Hash(token);
        PasswordTokenExpiresAt = expiresAt;
        return token;
    }

    /// <summary>Cambia la contraseña con el token del enlace; confirma el correo (el enlace llegó a él) y desbloquea.</summary>
    public void ResetPassword(string token, string passwordHash, DateTime now)
    {
        if (PasswordTokenHash is null || PasswordTokenExpiresAt.GetValueOrDefault() <= now || !Matches(PasswordTokenHash, token))
        {
            throw new ComgasException(ComgasErrors.InvalidToken, "The link is not valid or has expired.");
        }

        ChangePassword(passwordHash);
        MarkEmailConfirmed();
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

    /// <summary>Quita el doble factor y su clave (comgas.host disable-two-factor). False si no estaba activado.</summary>
    public bool DisableTwoFactor()
    {
        var wasEnabled = IsTwoFactorEnabled;
        IsTwoFactorEnabled = false;
        TwoFactorSecretProtected = null;
        TwoFactorLastStep = null;
        return wasEnabled;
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

    /// <summary>
    /// Cambia el correo con el que se entra (comgas.host change-email). La contraseña sigue igual; los enlaces enviados
    /// al correo anterior dejan de valer. El de un cliente queda sin confirmar, como al darse de alta.
    /// </summary>
    public void ChangeEmail(string email)
    {
        Email = NormalizeEmail(email);
        IsEmailConfirmed = IsEmailConfirmed && IsStaff;
        EmailTokenHash = null;
        EmailTokenExpiresAt = null;
        PasswordTokenHash = null;
        PasswordTokenExpiresAt = null;
    }

    /// <summary>Corrige el nombre de alguien del equipo.</summary>
    public void Rename(string fullName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        FullName = fullName.Trim();
    }

    /// <summary>Le quita el acceso: no puede entrar ni recibe enlaces para cambiar la contraseña.</summary>
    public void Deactivate() => IsActive = false;

    /// <summary>Le devuelve el acceso, sin el bloqueo por intentos fallidos.</summary>
    public void Activate()
    {
        IsActive = true;
        FailedLoginAttempts = 0;
        LockedUntil = null;
    }

    public void ChangeRole(AccountRole role)
    {
        if (!IsStaff || role == AccountRole.Customer)
        {
            throw new ArgumentOutOfRangeException(nameof(role), "Only staff roles change.");
        }

        Role = role;
        if (role != AccountRole.Manager)
        {
            SetPickupPoints([]);
        }
    }

    /// <summary>Los puntos que lleva un gestor, uno o varios. Un punto puede tener varios gestores.</summary>
    public void AssignToPickupPoints(IReadOnlyCollection<Guid> pickupPointIds)
    {
        ArgumentNullException.ThrowIfNull(pickupPointIds);
        if (Role != AccountRole.Manager)
        {
            throw new InvalidOperationException("Only managers have pickup points.");
        }

        SetPickupPoints([.. pickupPointIds.Distinct()]);
    }

    protected override IEnumerable<IEntity> GetChildEntities() => _pickupPoints;

    private void SetPickupPoints(IReadOnlyList<Guid> wanted)
    {
        foreach (var current in _pickupPoints)
        {
            if (!current.Deleted && !wanted.Contains(current.PickupPointId))
            {
                current.Delete();
            }
        }

        var kept = PickupPointIds;
        _pickupPoints.AddRange(wanted.Where(id => !kept.Contains(id)).Select(id => new ManagerPickupPoint(Id, id)));
    }

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static string NewToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>Compara en tiempo constante el token recibido con el hash guardado.</summary>
    private static bool Matches(string storedHash, string? token) =>
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(storedHash), Encoding.ASCII.GetBytes(Hash(token ?? string.Empty)));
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

    /// <summary>Los nombres, también los de quien ya se eliminó: el historial sigue diciendo quién hizo cada cosa.</summary>
    Task<IReadOnlyDictionary<Guid, string>> GetNames(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);
}

public interface IUserSessionRepository : IRepository<UserSession>
{
    Task<UserSession?> FindByKeyHash(string sessionKeyHash, CancellationToken cancellationToken);

    Task<IReadOnlyList<UserSession>> GetOfUser(Guid userId, CancellationToken cancellationToken);
}
