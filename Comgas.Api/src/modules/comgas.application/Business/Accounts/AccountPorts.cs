using Comgas.BuildingBlocks.Application.Users;
using Comgas.Domain.Users;

namespace Comgas.Application.Business.Accounts;

/// <summary>Hash de contraseñas (PBKDF2-SHA256 con sal).</summary>
public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string passwordHash, string password);
}

/// <summary>Doble factor TOTP (RFC 6238, 30 s, 6 dígitos).</summary>
public interface ITwoFactorAuthenticator
{
    string GenerateSecret();

    /// <summary>otpauth:// para el QR de la app de autenticación.</summary>
    string ProvisioningUri(string secret, string email);

    /// <summary>El paso aceptado (con ±1 de margen) o null si el código no vale.</summary>
    long? Verify(string secret, string code, DateTime now);
}

/// <summary>Abre y cierra la sesión de la cookie (el host emite la cookie y guarda la sesión en servidor).</summary>
public interface ISessionManager
{
    /// <summary>Con setupOnly, sesión limitada TwoFactorSetupPending: solo puede configurar el doble factor.</summary>
    Task SignIn(User user, bool setupOnly, CancellationToken cancellationToken);

    Task SignOut(CancellationToken cancellationToken);

    /// <summary>Revoca todas las sesiones del usuario (al desactivarlo o cambiar la contraseña).</summary>
    Task RevokeAll(Guid userId, CancellationToken cancellationToken);
}

/// <summary>Enlaces de la web en los correos de cuenta.</summary>
public interface IAccountLinks
{
    string PasswordUrl(string email, string token, bool isInvitation);

    string EmailConfirmationUrl(Guid userId, string token);
}

/// <param name="PickupPointIds">Los puntos de un gestor; vacío en los demás y en un gestor sin puntos, que no ve ningún pedido.</param>
public sealed record CurrentUserDto(Guid UserId, string Email, string FullName, UserRole Role, bool IsTwoFactorEnabled, bool TwoFactorSetupRequired, string LanguageCode, bool IsEmailConfirmed, string? Phone, string? CountryId, IReadOnlyList<Guid> PickupPointIds);

public sealed record TwoFactorSetupDto(string Secret, string ProvisioningUri);

public static class AccountRoles
{
    /// <summary>Rol de la sesión limitada de un gestor sin doble factor.</summary>
    public const string TwoFactorSetupPending = nameof(TwoFactorSetupPending);

    public static UserRole ToUserRole(this AccountRole role) =>
        role switch
        {
            AccountRole.Administrator => UserRole.Administrator,
            AccountRole.AdministrativeDirector => UserRole.AdministrativeDirector,
            AccountRole.Manager => UserRole.Manager,
            _ => UserRole.Customer,
        };

    /// <summary>El de alguien del equipo.</summary>
    public static AccountRole ToStaffRole(this UserRole role) =>
        role switch
        {
            UserRole.Administrator => AccountRole.Administrator,
            UserRole.AdministrativeDirector => AccountRole.AdministrativeDirector,
            _ => AccountRole.Manager,
        };

    public static CurrentUserDto ToDto(this User user, bool setupRequired) =>
        new(user.Id, user.Email, user.FullName, user.Role.ToUserRole(), user.IsTwoFactorEnabled, setupRequired, user.LanguageCode, user.IsEmailConfirmed, user.Phone, user.CountryId, user.PickupPointIds);
}
