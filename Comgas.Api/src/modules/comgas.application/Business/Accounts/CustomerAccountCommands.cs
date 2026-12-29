using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Comgas.Application.Business.Contracts;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain;
using Comgas.Domain.Emails;
using Comgas.Domain.Users;
using Microsoft.Extensions.Options;

namespace Comgas.Application.Business.Accounts;

/// <summary>
/// POST ~/accounts: alta de un cliente. Queda con la sesión iniciada y el correo sin confirmar; se le envía el enlace de
/// confirmación (válido 24 horas). Un correo ya registrado responde 409.
/// </summary>
public sealed record RegisterCustomerCommand : Command<RegisterCustomerDto>
{
    [Required, EmailAddress, MaxLength(User.EmailMaxLength)]
    public required string Email { get; init; }

    [Required, StringLength(128, MinimumLength = 12)]
    public required string Password { get; init; }

    [Required, StringLength(120, MinimumLength = 2)]
    public required string FullName { get; init; }

    [StringLength(User.PhoneMaxLength)]
    public string? Phone { get; init; }

    [Required, RegularExpression("^[A-Za-z]{2}$")]
    public required string CountryId { get; init; }

    [Required, RegularExpression("^(es|en)$")]
    public required string LanguageCode { get; init; }

    /// <summary>Tiene que ser true: acepta las condiciones de uso y la política de privacidad.</summary>
    [Range(typeof(bool), "true", "true")]
    public bool AcceptsTerms { get; init; }
}

public sealed record RegisterCustomerDto(Guid UserId, string Email, bool IsEmailConfirmed);

public sealed class RegisterCustomerCommandHandler(
    IUnitOfWork unitOfWork,
    IUserRepository users,
    IPasswordHasher hasher,
    IOutboxEmailRepository outboxEmails,
    IAccountLinks links,
    ISessionManager sessions,
    IOptions<ContractOptions> options,
    IDateTimeProvider clock) : CommandHandler<RegisterCustomerCommand, RegisterCustomerDto>(unitOfWork)
{
    public override async Task<RegisterCustomerDto> Handle(RegisterCustomerCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (await users.FindByEmail(User.NormalizeEmail(command.Email), cancellationToken) is not null)
        {
            throw new DuplicateEntryException(nameof(User));
        }

        var now = clock.UtcNow;
        var user = User.RegisterCustomer(command.Email, command.FullName, hasher.Hash(command.Password), command.Phone,
            command.CountryId, command.LanguageCode, options.Value.TermsVersion, now);
        user.RegisterSuccessfulLogin(now);
        users.Insert(user);
        EmailConfirmation.Queue(user, outboxEmails, links, clock);
        await UnitOfWork.CommitAsync(cancellationToken);
        await sessions.SignIn(user, setupOnly: false, cancellationToken);
        return new RegisterCustomerDto(user.Id, user.Email, user.IsEmailConfirmed);
    }
}

/// <summary>PUT ~/accounts/me/profile: el cliente corrige su nombre, su teléfono, su país o su idioma.</summary>
public sealed record UpdateCustomerProfileCommand : Command<CurrentUserDto>
{
    [Required, StringLength(120, MinimumLength = 2)]
    public required string FullName { get; init; }

    [StringLength(User.PhoneMaxLength)]
    public string? Phone { get; init; }

    [Required, RegularExpression("^[A-Za-z]{2}$")]
    public required string CountryId { get; init; }

    [Required, RegularExpression("^(es|en)$")]
    public required string LanguageCode { get; init; }
}

public sealed class UpdateCustomerProfileCommandHandler(IUnitOfWork unitOfWork, IUserRepository users, IUserContextProvider currentUser)
    : CommandHandler<UpdateCustomerProfileCommand, CurrentUserDto>(unitOfWork)
{
    public override async Task<CurrentUserDto> Handle(UpdateCustomerProfileCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var user = await users.GetById(currentUser.GetRequiredUserId(), cancellationToken);
        user.UpdateProfile(command.FullName, command.Phone, command.CountryId, command.LanguageCode);
        await UnitOfWork.CommitAsync(cancellationToken);
        return user.ToDto(setupRequired: false);
    }
}

/// <summary>PUT ~/accounts/me/staff-profile: un gestor o la dirección comercial corrige su nombre y su idioma; lo demás lo lleva un administrador.</summary>
public sealed record UpdateStaffProfileCommand : Command<CurrentUserDto>
{
    [Required, StringLength(120, MinimumLength = 2)]
    public required string FullName { get; init; }

    [Required, RegularExpression("^(es|en)$")]
    public required string LanguageCode { get; init; }
}

public sealed class UpdateStaffProfileCommandHandler(IUnitOfWork unitOfWork, IUserRepository users, IUserContextProvider currentUser)
    : CommandHandler<UpdateStaffProfileCommand, CurrentUserDto>(unitOfWork)
{
    public override async Task<CurrentUserDto> Handle(UpdateStaffProfileCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var user = await users.GetById(currentUser.GetRequiredUserId(), cancellationToken);
        user.UpdateStaffProfile(command.FullName, command.LanguageCode);
        await UnitOfWork.CommitAsync(cancellationToken);
        return user.ToDto(setupRequired: false);
    }
}

/// <summary>POST ~/accounts/email-confirmations: confirma el correo con el enlace recibido. Enlace caducado o usado: InvalidToken.</summary>
public sealed record ConfirmEmailCommand : Command
{
    [Required]
    public required Guid UserId { get; init; }

    [Required, MaxLength(100)]
    public required string Token { get; init; }
}

public sealed class ConfirmEmailCommandHandler(IUnitOfWork unitOfWork, IUserRepository users, IDateTimeProvider clock)
    : CommandHandler<ConfirmEmailCommand>(unitOfWork)
{
    public override async Task Handle(ConfirmEmailCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        // Usuario desconocido o ya confirmado: el mismo InvalidToken, sin decir si el usuario existe.
        var user = await users.FindById(command.UserId, cancellationToken);
        if (user is null || user.IsEmailConfirmed)
        {
            throw new ComgasException(ComgasErrors.InvalidToken, "The link is not valid or has expired.");
        }

        user.ConfirmEmail(command.Token, clock.UtcNow);
        await UnitOfWork.CommitAsync(cancellationToken);
    }
}

/// <summary>POST ~/accounts/email-confirmations/resend: nuevo enlace para la sesión actual (el anterior deja de valer).</summary>
public sealed record ResendEmailConfirmationCommand : Command;

public sealed class ResendEmailConfirmationCommandHandler(
    IUnitOfWork unitOfWork,
    IUserRepository users,
    IUserContextProvider currentUser,
    IOutboxEmailRepository outboxEmails,
    IAccountLinks links,
    IDateTimeProvider clock) : CommandHandler<ResendEmailConfirmationCommand>(unitOfWork)
{
    public override async Task Handle(ResendEmailConfirmationCommand command, CancellationToken cancellationToken)
    {
        var user = await users.GetById(currentUser.GetRequiredUserId(), cancellationToken);
        EmailConfirmation.Queue(user, outboxEmails, links, clock);
        await UnitOfWork.CommitAsync(cancellationToken);
    }
}

public static class EmailConfirmation
{
    public static readonly TimeSpan Validity = TimeSpan.FromHours(24);

    public static void Queue(User user, IOutboxEmailRepository outboxEmails, IAccountLinks links, IDateTimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(outboxEmails);
        ArgumentNullException.ThrowIfNull(links);
        ArgumentNullException.ThrowIfNull(clock);
        var token = user.IssueEmailConfirmationToken(clock.UtcNow.Add(Validity));
        var data = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["fullName"] = user.FullName,
            ["confirmationUrl"] = links.EmailConfirmationUrl(user.Id, token),
        });
        outboxEmails.Insert(OutboxEmail.Queue(user.Email, EmailTemplateCode.AccountVerify, user.LanguageCode, data));
    }
}
