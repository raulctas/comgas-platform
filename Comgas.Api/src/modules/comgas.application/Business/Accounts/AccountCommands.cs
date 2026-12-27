using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Comgas.Application.Business.Contracts;
using Comgas.Application.Business.Security;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain;
using Comgas.Domain.Emails;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Users;
using Microsoft.Extensions.Options;

namespace Comgas.Application.Business.Accounts;

/// <summary>
/// POST ~/sessions. Credenciales mal o cuenta inactiva: InvalidCredentials (sin decir cuál). Tras 5 fallos seguidos,
/// AccountLocked 15 minutos. Gestores: con doble factor activo hace falta el código (TwoFactorCodeRequired); sin él,
/// sesión limitada para configurarlo.
/// </summary>
public sealed record LoginCommand : Command<CurrentUserDto>
{
    [Required, EmailAddress, MaxLength(User.EmailMaxLength)]
    public required string Email { get; init; }

    [Required, MaxLength(128)]
    public required string Password { get; init; }

    [RegularExpression("^[0-9]{6}$")]
    public string? TwoFactorCode { get; init; }
}

public sealed class LoginCommandHandler(
    IUnitOfWork unitOfWork,
    IUserRepository users,
    IPasswordHasher hasher,
    ITwoFactorAuthenticator twoFactor,
    ISecretProtector protector,
    ISessionManager sessions,
    IDateTimeProvider clock,
    IOptions<AccountOptions> options) : CommandHandler<LoginCommand, CurrentUserDto>(unitOfWork)
{
    public override async Task<CurrentUserDto> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var now = clock.UtcNow;
        var user = await users.FindByEmail(User.NormalizeEmail(command.Email), cancellationToken);
        if (user is null || !user.IsActive || user.PasswordHash is null)
        {
            // Mismo coste que una contraseña real: no se distingue si el correo existe.
            hasher.Verify(DummyHash.Value(hasher), command.Password);
            throw InvalidCredentials();
        }

        if (user.IsLockedOut(now))
        {
            throw new ComgasException(ComgasErrors.AccountLocked, "Too many failed attempts: try again later.",
                new Dictionary<string, object?> { ["lockedUntil"] = user.LockedUntil });
        }

        if (!hasher.Verify(user.PasswordHash, command.Password))
        {
            await Fail(user, now, cancellationToken);
            throw InvalidCredentials();
        }

        // Administrador sin doble factor, si es obligatorio: sesión limitada que solo sirve para activarlo.
        var setupOnly = user.MustSetUpTwoFactor(options.Value.AdministratorsRequireTwoFactor);
        if (user.IsTwoFactorEnabled)
        {
            if (string.IsNullOrEmpty(command.TwoFactorCode))
            {
                throw new ComgasException(ComgasErrors.TwoFactorCodeRequired, "Enter the code of your authenticator app.");
            }
            else
            {
                var step = twoFactor.Verify(protector.Unprotect(user.TwoFactorSecretProtected!), command.TwoFactorCode, now);
                if (step is null || !user.UseTwoFactorStep(step.Value))
                {
                    await Fail(user, now, cancellationToken);
                    throw new ComgasException(ComgasErrors.InvalidTwoFactorCode, "The code is not valid.");
                }
            }
        }

        user.RegisterSuccessfulLogin(now);
        await UnitOfWork.CommitAsync(cancellationToken);
        await sessions.SignIn(user, setupOnly, cancellationToken);
        return user.ToDto(setupOnly);
    }

    private async Task Fail(User user, DateTime now, CancellationToken cancellationToken)
    {
        user.RegisterFailedLogin(now);
        await UnitOfWork.CommitAsync(cancellationToken);
    }

    private static ComgasException InvalidCredentials() =>
        new(ComgasErrors.InvalidCredentials, "The email or the password is not correct.");
}

/// <summary>Hash fijo para igualar el tiempo de respuesta cuando el usuario no existe.</summary>
internal static class DummyHash
{
    private static string? _value;

    public static string Value(IPasswordHasher hasher) => _value ??= hasher.Hash(Guid.NewGuid().ToString());
}

/// <summary>DELETE ~/sessions/current.</summary>
public sealed record LogoutCommand : Command;

public sealed class LogoutCommandHandler(IUnitOfWork unitOfWork, ISessionManager sessions) : CommandHandler<LogoutCommand>(unitOfWork)
{
    public override Task Handle(LogoutCommand command, CancellationToken cancellationToken) => sessions.SignOut(cancellationToken);
}

/// <summary>
/// POST ~/accounts/me/two-factor. Sin código devuelve una clave nueva (y su otpauth://); con código la activa y la sesión
/// pasa a la de su rol.
/// </summary>
public sealed record ConfigureTwoFactorCommand : Command<ConfigureTwoFactorResult>
{
    [RegularExpression("^[0-9]{6}$")]
    public string? Code { get; init; }
}

public sealed record ConfigureTwoFactorResult(TwoFactorSetupDto? Setup, CurrentUserDto? User);

public sealed class ConfigureTwoFactorCommandHandler(
    IUnitOfWork unitOfWork,
    IUserRepository users,
    IUserContextProvider currentUser,
    ITwoFactorAuthenticator twoFactor,
    ISecretProtector protector,
    ISessionManager sessions,
    IDateTimeProvider clock) : CommandHandler<ConfigureTwoFactorCommand, ConfigureTwoFactorResult>(unitOfWork)
{
    public override async Task<ConfigureTwoFactorResult> Handle(ConfigureTwoFactorCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var user = await users.GetById(currentUser.GetRequiredUserId(), cancellationToken);
        if (command.Code is null)
        {
            var secret = twoFactor.GenerateSecret();
            user.StartTwoFactorSetup(protector.Protect(secret));
            await UnitOfWork.CommitAsync(cancellationToken);
            return new ConfigureTwoFactorResult(new TwoFactorSetupDto(secret, twoFactor.ProvisioningUri(secret, user.Email)), null);
        }

        if (user.TwoFactorSecretProtected is null || user.IsTwoFactorEnabled)
        {
            throw new ConflictException(ComgasErrors.TwoFactorSetupRequired, "Request a two-factor key first.");
        }

        var step = twoFactor.Verify(protector.Unprotect(user.TwoFactorSecretProtected), command.Code, clock.UtcNow)
            ?? throw new ComgasException(ComgasErrors.InvalidTwoFactorCode, "The code is not valid.");
        user.EnableTwoFactor(step);
        await UnitOfWork.CommitAsync(cancellationToken);
        await sessions.SignIn(user, setupOnly: false, cancellationToken);
        return new ConfigureTwoFactorResult(null, user.ToDto(setupRequired: false));
    }
}

/// <summary>POST ~/password-resets: deja en cola account.reset; responde igual exista o no el correo.</summary>
public sealed record RequestPasswordResetCommand : Command
{
    [Required, EmailAddress, MaxLength(User.EmailMaxLength)]
    public required string Email { get; init; }
}

public sealed class RequestPasswordResetCommandHandler(
    IUnitOfWork unitOfWork,
    IUserRepository users,
    IOutboxEmailRepository outboxEmails,
    IAccountLinks links,
    IDateTimeProvider clock) : CommandHandler<RequestPasswordResetCommand>(unitOfWork)
{
    public override async Task Handle(RequestPasswordResetCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var user = await users.FindByEmail(User.NormalizeEmail(command.Email), cancellationToken);
        if (user is null || !user.IsActive)
        {
            return;
        }

        var token = user.IssuePasswordToken(clock.UtcNow.AddHours(1));
        var data = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["fullName"] = user.FullName,
            ["resetUrl"] = links.PasswordUrl(user.Email, token, isInvitation: false),
        });
        outboxEmails.Insert(OutboxEmail.Queue(user.Email, EmailTemplateCode.AccountReset, user.LanguageCode, data));
        await UnitOfWork.CommitAsync(cancellationToken);
    }
}

/// <summary>PUT ~/password-resets: crea o cambia la contraseña con el token del enlace y cierra las demás sesiones.</summary>
public sealed record ResetPasswordCommand : Command
{
    [Required, EmailAddress, MaxLength(User.EmailMaxLength)]
    public required string Email { get; init; }

    [Required, MaxLength(100)]
    public required string Token { get; init; }

    [Required, MinLength(12), MaxLength(128)]
    public required string Password { get; init; }
}

public sealed class ResetPasswordCommandHandler(
    IUnitOfWork unitOfWork,
    IUserRepository users,
    IPasswordHasher hasher,
    ISessionManager sessions,
    IDateTimeProvider clock) : CommandHandler<ResetPasswordCommand>(unitOfWork)
{
    public override async Task Handle(ResetPasswordCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var user = await users.FindByEmail(User.NormalizeEmail(command.Email), cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new ComgasException(ComgasErrors.InvalidToken, "The link is not valid or has expired.");
        }

        user.ResetPassword(command.Token, hasher.Hash(command.Password), clock.UtcNow);
        await UnitOfWork.CommitAsync(cancellationToken);
        await sessions.RevokeAll(user.Id, cancellationToken);
    }
}

/// <summary>PUT ~/accounts/me/password: cambio con la contraseña actual.</summary>
public sealed record ChangePasswordCommand : Command
{
    [Required, MaxLength(128)]
    public required string CurrentPassword { get; init; }

    [Required, MinLength(12), MaxLength(128)]
    public required string NewPassword { get; init; }
}

public sealed class ChangePasswordCommandHandler(
    IUnitOfWork unitOfWork,
    IUserRepository users,
    IUserContextProvider currentUser,
    IPasswordHasher hasher) : CommandHandler<ChangePasswordCommand>(unitOfWork)
{
    public override async Task Handle(ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var user = await users.GetById(currentUser.GetRequiredUserId(), cancellationToken);
        if (user.PasswordHash is null || !hasher.Verify(user.PasswordHash, command.CurrentPassword))
        {
            throw new ComgasException(ComgasErrors.InvalidCredentials, "The current password is not correct.");
        }

        user.ChangePassword(hasher.Hash(command.NewPassword));
        await UnitOfWork.CommitAsync(cancellationToken);
    }
}

/// <summary>POST ~/management/staff-members: crea el gestor sin contraseña y deja en cola staff.invite (enlace de 48 h).</summary>
public sealed record InviteStaffMemberCommand : Command<Guid>, IValidatableObject
{
    [Required, EmailAddress, MaxLength(User.EmailMaxLength)]
    public required string Email { get; init; }

    [Required, MaxLength(User.FullNameMaxLength)]
    public required string FullName { get; init; }

    [AllowedValues(UserRole.Manager, UserRole.Administrator, UserRole.AdministrativeDirector)]
    public required UserRole Role { get; init; }

    /// <summary>Los puntos que lleva; al menos uno en un gestor y sin efecto en los demás.</summary>
    public IReadOnlyList<Guid> PickupPointIds { get; init; } = [];

    [Required, RegularExpression("^(es|en)$")]
    public string LanguageCode { get; init; } = EmailLanguage.Spanish;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) => StaffPickupPoints.Validate(Role, PickupPointIds);
}

/// <summary>Los puntos de entrega de un gestor, al darlo de alta o cambiar sus datos.</summary>
internal static class StaffPickupPoints
{
    public static IEnumerable<ValidationResult> Validate(UserRole role, IReadOnlyList<Guid> pickupPointIds)
    {
        if (role == UserRole.Manager && pickupPointIds.Count == 0)
        {
            yield return new ValidationResult("A manager needs a pickup point.", ["PickupPointIds"]);
        }
    }

    /// <summary>NotFoundException si alguno no existe.</summary>
    public static async Task Assign(User user, IReadOnlyList<Guid> pickupPointIds, IPickupPointRepository pickupPoints, CancellationToken cancellationToken)
    {
        if (user.Role != AccountRole.Manager)
        {
            return;
        }

        var found = (await pickupPoints.GetByIds(pickupPointIds, cancellationToken)).Select(point => point.Id).ToList();
        if (pickupPointIds.Except(found).ToList() is { Count: > 0 } missing)
        {
            throw new NotFoundException(nameof(PickupPoint), missing[0]);
        }

        user.AssignToPickupPoints(found);
    }
}

public sealed class InviteStaffMemberCommandHandler(
    IUnitOfWork unitOfWork,
    IUserRepository users,
    IPickupPointRepository pickupPoints,
    IOutboxEmailRepository outboxEmails,
    IAccountLinks links,
    IDateTimeProvider clock) : CommandHandler<InviteStaffMemberCommand, Guid>(unitOfWork)
{
    public override async Task<Guid> Handle(InviteStaffMemberCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (await users.FindByEmail(User.NormalizeEmail(command.Email), cancellationToken) is not null)
        {
            throw new DuplicateEntryException(nameof(User));
        }

        var user = User.InviteStaff(command.Email, command.FullName, command.Role.ToStaffRole(), command.LanguageCode);
        await StaffPickupPoints.Assign(user, command.PickupPointIds, pickupPoints, cancellationToken);
        users.Insert(user);
        StaffInvitation.Queue(user, outboxEmails, links, clock);
        await UnitOfWork.CommitAsync(cancellationToken);
        return user.Id;
    }
}

public static class StaffInvitation
{
    public static void Queue(User user, IOutboxEmailRepository outboxEmails, IAccountLinks links, IDateTimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(outboxEmails);
        ArgumentNullException.ThrowIfNull(links);
        ArgumentNullException.ThrowIfNull(clock);
        var token = user.IssuePasswordToken(clock.UtcNow.AddHours(48));
        var spanish = user.LanguageCode == EmailLanguage.Spanish;
        var data = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["fullName"] = user.FullName,
            ["role"] = DescribeRole(user.Role, spanish),
            ["inviteUrl"] = links.PasswordUrl(user.Email, token, isInvitation: true),
        });
        outboxEmails.Insert(OutboxEmail.Queue(user.Email, EmailTemplateCode.StaffInvite, user.LanguageCode, data));
    }

    private static string DescribeRole(AccountRole role, bool spanish)
    {
        var (inSpanish, inEnglish) = RoleNames[role];
        return spanish ? inSpanish : inEnglish;
    }

    private static readonly Dictionary<AccountRole, (string Spanish, string English)> RoleNames = new()
    {
        [AccountRole.Manager] = ("gestor", "manager"),
        [AccountRole.AdministrativeDirector] = ("directora administrativa", "administrative director"),
        [AccountRole.Administrator] = ("administrador", "administrator"),
    };
}

/// <summary>GET ~/accounts/me (401 sin sesión).</summary>
public sealed record GetCurrentUserQuery : Query<CurrentUserDto>;

public sealed class GetCurrentUserQueryHandler(
    IUserRepository users,
    IUserContextProvider currentUser,
    IOptions<AccountOptions> options) : QueryHandler<GetCurrentUserQuery, CurrentUserDto>
{
    public override async Task<CurrentUserDto> Handle(GetCurrentUserQuery query, CancellationToken cancellationToken)
    {
        var user = await users.GetById(currentUser.GetRequiredUserId(), cancellationToken);
        return user.ToDto(setupRequired: user.MustSetUpTwoFactor(options.Value.AdministratorsRequireTwoFactor));
    }
}
