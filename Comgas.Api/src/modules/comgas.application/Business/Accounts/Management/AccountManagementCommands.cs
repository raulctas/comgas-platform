using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain;
using Comgas.Domain.Contacts;
using Comgas.Domain.Contracts;
using Comgas.Domain.Emails;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Users;

namespace Comgas.Application.Business.Accounts.Management;

/// <summary>POST ~/management/customers: crea la cuenta sin contraseña y deja en cola account.invite (enlace de 48 h).</summary>
public sealed record InviteCustomerCommand : Command<Guid>
{
    [Required, EmailAddress, MaxLength(User.EmailMaxLength)]
    public required string Email { get; init; }

    [Required, StringLength(120, MinimumLength = 2)]
    public required string FullName { get; init; }

    [StringLength(User.PhoneMaxLength)]
    public string? Phone { get; init; }

    [Required, RegularExpression("^[A-Za-z]{2}$")]
    public required string CountryId { get; init; }

    [Required, RegularExpression("^(es|en)$")]
    public required string LanguageCode { get; init; }
}

public sealed class InviteCustomerCommandHandler(IUnitOfWork unitOfWork, IUserRepository users, AccountMessages messages)
    : CommandHandler<InviteCustomerCommand, Guid>(unitOfWork)
{
    public override async Task<Guid> Handle(InviteCustomerCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        await users.EnsureEmailIsFree(command.Email, null, cancellationToken);
        var user = User.InviteCustomer(command.Email, command.FullName, command.Phone, command.CountryId, command.LanguageCode);
        users.Insert(user);
        messages.SendInvitation(user);
        await UnitOfWork.CommitAsync(cancellationToken);
        return user.Id;
    }
}

/// <summary>
/// PUT ~/management/customers/{customerId}: corrige los datos de la cuenta; los del contrato se corrigen en su ficha. Si
/// cambia el correo, cierra sus sesiones y envía el enlace al nuevo.
/// </summary>
public sealed record UpdateCustomerCommand : Command
{
    [JsonIgnore]
    public Guid UserId { get; init; }

    [Required, EmailAddress, MaxLength(User.EmailMaxLength)]
    public required string Email { get; init; }

    [Required, StringLength(120, MinimumLength = 2)]
    public required string FullName { get; init; }

    [StringLength(User.PhoneMaxLength)]
    public string? Phone { get; init; }

    [Required, RegularExpression("^[A-Za-z]{2}$")]
    public required string CountryId { get; init; }

    [Required, RegularExpression("^(es|en)$")]
    public required string LanguageCode { get; init; }
}

public sealed class UpdateCustomerCommandHandler(IUnitOfWork unitOfWork, IUserRepository users, AccountMessages messages, ISessionManager sessions)
    : CommandHandler<UpdateCustomerCommand>(unitOfWork)
{
    public override async Task Handle(UpdateCustomerCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var user = await users.GetAccount(command.UserId, isStaff: false, cancellationToken);
        await users.EnsureEmailIsFree(command.Email, user, cancellationToken);
        user.UpdateProfile(command.FullName, command.Phone, command.CountryId, command.LanguageCode);
        var emailChanged = user.Email != User.NormalizeEmail(command.Email);
        if (emailChanged)
        {
            user.ChangeEmail(command.Email);
            messages.SendLinkToNewEmail(user);
        }

        await UnitOfWork.CommitAsync(cancellationToken);
        if (emailChanged)
        {
            await sessions.RevokeAll(user.Id, cancellationToken);
        }
    }
}

/// <summary>POST ~/management/customers/{customerId}/email-confirmation: lo da por confirmado sin el enlace.</summary>
public sealed record ConfirmCustomerEmailCommand(Guid UserId) : Command;

public sealed class ConfirmCustomerEmailCommandHandler(IUnitOfWork unitOfWork, IUserRepository users) : CommandHandler<ConfirmCustomerEmailCommand>(unitOfWork)
{
    public override async Task Handle(ConfirmCustomerEmailCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        (await users.GetAccount(command.UserId, isStaff: false, cancellationToken)).MarkEmailConfirmed();
        await UnitOfWork.CommitAsync(cancellationToken);
    }
}

/// <summary>
/// DELETE ~/management/customers/{customerId}: borrado lógico de la cuenta y de las personas que recogen; el correo queda
/// libre. El contrato se borra con ella o, si tiene pedidos, se da de baja y se conserva con ellos. Con pedidos abiertos o
/// dinero por devolver no se puede (CustomerHasPendingOrders).
/// </summary>
public sealed record DeleteCustomerCommand(Guid UserId) : Command;

public sealed class DeleteCustomerCommandHandler(
    IUnitOfWork unitOfWork,
    IUserRepository users,
    IContractRepository contracts,
    IContactRepository contacts,
    IPeopleReadRepository people,
    ISessionManager sessions) : CommandHandler<DeleteCustomerCommand>(unitOfWork)
{
    public override async Task Handle(DeleteCustomerCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var user = await users.GetAccount(command.UserId, isStaff: false, cancellationToken);
        if (await contracts.FindByOwner(user.Id, cancellationToken) is { } contract)
        {
            var orders = await people.CountOrders(contract.Id, cancellationToken);
            if (orders.Pending > 0)
            {
                throw new ConflictException(ComgasErrors.CustomerHasPendingOrders, "The customer has open orders or refunds to be made.");
            }

            if (orders.Total > 0)
            {
                contract.ChangeStatus(ContractStatus.Terminated, "Cliente eliminado");
            }
            else
            {
                contract.Delete();
            }
        }

        foreach (var contact in await contacts.GetByOwner(user.Id, cancellationToken))
        {
            contact.Delete();
        }

        user.Delete();
        await UnitOfWork.CommitAsync(cancellationToken);
        await sessions.RevokeAll(user.Id, cancellationToken);
    }
}

/// <summary>
/// PUT ~/management/staff-members/{userId}: corrige nombre, correo y rol. Nadie cambia su propio rol, así que siempre queda
/// un administrador. Si cambia el correo o el rol de otra persona, cierra sus sesiones.
/// </summary>
public sealed record UpdateStaffMemberCommand : Command, IValidatableObject
{
    [JsonIgnore]
    public Guid UserId { get; init; }

    [Required, EmailAddress, MaxLength(User.EmailMaxLength)]
    public required string Email { get; init; }

    [Required, StringLength(120, MinimumLength = 2)]
    public required string FullName { get; init; }

    [AllowedValues(UserRole.Manager, UserRole.Administrator, UserRole.AdministrativeDirector)]
    public required UserRole Role { get; init; }

    /// <summary>Los puntos que lleva; al menos uno en un gestor y sin efecto en los demás.</summary>
    public IReadOnlyList<Guid> PickupPointIds { get; init; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) => StaffPickupPoints.Validate(Role, PickupPointIds);
}

public sealed class UpdateStaffMemberCommandHandler(
    IUnitOfWork unitOfWork,
    IUserRepository users,
    IPickupPointRepository pickupPoints,
    IUserContextProvider currentUser,
    AccountMessages messages,
    ISessionManager sessions) : CommandHandler<UpdateStaffMemberCommand>(unitOfWork)
{
    public override async Task Handle(UpdateStaffMemberCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var user = await users.GetAccount(command.UserId, isStaff: true, cancellationToken);
        await users.EnsureEmailIsFree(command.Email, user, cancellationToken);
        var isSelf = user.Id == currentUser.UserId;
        var roleChanged = user.Role.ToUserRole() != command.Role;
        if (roleChanged && isSelf)
        {
            throw new ConflictException(ComgasErrors.CannotChangeOwnRole, "Nobody changes their own role.");
        }

        user.Rename(command.FullName);
        user.ChangeRole(command.Role.ToStaffRole());
        await StaffPickupPoints.Assign(user, command.PickupPointIds, pickupPoints, cancellationToken);
        var emailChanged = user.Email != User.NormalizeEmail(command.Email);
        if (emailChanged)
        {
            user.ChangeEmail(command.Email);
            messages.SendLinkToNewEmail(user);
        }

        await UnitOfWork.CommitAsync(cancellationToken);
        if ((emailChanged || roleChanged) && !isSelf)
        {
            await sessions.RevokeAll(user.Id, cancellationToken);
        }
    }
}

/// <summary>
/// PUT ~/management/customers|staff-members/{userId}/access: quita el acceso y cierra sus sesiones, o se lo devuelve. Nadie
/// se lo quita a sí mismo.
/// </summary>
public sealed record ChangeAccountAccessCommand : Command
{
    [JsonIgnore]
    public Guid UserId { get; init; }

    [JsonIgnore]
    public bool IsStaff { get; init; }

    public required bool IsActive { get; init; }
}

public sealed class ChangeAccountAccessCommandHandler(IUnitOfWork unitOfWork, IUserRepository users, IUserContextProvider currentUser, ISessionManager sessions)
    : CommandHandler<ChangeAccountAccessCommand>(unitOfWork)
{
    public override async Task Handle(ChangeAccountAccessCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var user = await users.GetAccount(command.UserId, command.IsStaff, cancellationToken);
        if (command.IsActive)
        {
            user.Activate();
            await UnitOfWork.CommitAsync(cancellationToken);
            return;
        }

        user.EnsureIsNot(currentUser);
        user.Deactivate();
        await UnitOfWork.CommitAsync(cancellationToken);
        await sessions.RevokeAll(user.Id, cancellationToken);
    }
}

/// <summary>POST ~/management/customers|staff-members/{userId}/invitations: otro enlace de 48 h; el anterior deja de valer.</summary>
public sealed record ResendInvitationCommand(Guid UserId, bool IsStaff) : Command;

public sealed class ResendInvitationCommandHandler(IUnitOfWork unitOfWork, IUserRepository users, AccountMessages messages)
    : CommandHandler<ResendInvitationCommand>(unitOfWork)
{
    public override async Task Handle(ResendInvitationCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var user = await users.GetAccount(command.UserId, command.IsStaff, cancellationToken);
        if (!user.IsInvitationPending)
        {
            throw new ConflictException(ComgasErrors.InvitationAlreadyAccepted, "The user already has a password.");
        }

        messages.SendInvitation(user);
        await UnitOfWork.CommitAsync(cancellationToken);
    }
}

/// <summary>DELETE ~/management/staff-members/{userId}/two-factor: para quien ha perdido el móvil. Cierra sus sesiones.</summary>
public sealed record DisableStaffTwoFactorCommand(Guid UserId) : Command;

public sealed class DisableStaffTwoFactorCommandHandler(IUnitOfWork unitOfWork, IUserRepository users, IUserContextProvider currentUser, ISessionManager sessions)
    : CommandHandler<DisableStaffTwoFactorCommand>(unitOfWork)
{
    public override async Task Handle(DisableStaffTwoFactorCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var user = await users.GetAccount(command.UserId, isStaff: true, cancellationToken);
        user.EnsureIsNot(currentUser);
        user.DisableTwoFactor();
        await UnitOfWork.CommitAsync(cancellationToken);
        await sessions.RevokeAll(user.Id, cancellationToken);
    }
}

/// <summary>DELETE ~/management/staff-members/{userId}: borrado lógico; su nombre sigue en el historial y su correo queda libre.</summary>
public sealed record DeleteStaffMemberCommand(Guid UserId) : Command;

public sealed class DeleteStaffMemberCommandHandler(IUnitOfWork unitOfWork, IUserRepository users, IUserContextProvider currentUser, ISessionManager sessions)
    : CommandHandler<DeleteStaffMemberCommand>(unitOfWork)
{
    public override async Task Handle(DeleteStaffMemberCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var user = await users.GetAccount(command.UserId, isStaff: true, cancellationToken);
        user.EnsureIsNot(currentUser);
        user.Delete();
        await UnitOfWork.CommitAsync(cancellationToken);
        await sessions.RevokeAll(user.Id, cancellationToken);
    }
}

/// <summary>Los correos que recibe una cuenta gestionada desde el panel.</summary>
public sealed class AccountMessages(IOutboxEmailRepository outboxEmails, IAccountLinks links, IDateTimeProvider clock)
{
    public void SendInvitation(User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        if (user.IsStaff)
        {
            StaffInvitation.Queue(user, outboxEmails, links, clock);
            return;
        }

        var token = user.IssuePasswordToken(clock.UtcNow.AddHours(48));
        var data = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["fullName"] = user.FullName,
            ["inviteUrl"] = links.PasswordUrl(user.Email, token, isInvitation: true),
        });
        outboxEmails.Insert(OutboxEmail.Queue(user.Email, EmailTemplateCode.AccountInvite, user.LanguageCode, data));
    }

    /// <summary>Los enlaces enviados al correo anterior ya no valen: la invitación, si sigue pendiente, o el de confirmarlo.</summary>
    public void SendLinkToNewEmail(User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        if (user.IsInvitationPending)
        {
            SendInvitation(user);
        }
        else if (!user.IsStaff)
        {
            EmailConfirmation.Queue(user, outboxEmails, links, clock);
        }
    }
}

internal static class ManagedAccounts
{
    /// <summary>404 también si es de los otros: un cliente no se gestiona como gestor, ni al revés.</summary>
    public static async Task<User> GetAccount(this IUserRepository users, Guid userId, bool isStaff, CancellationToken cancellationToken)
    {
        var user = await users.GetById(userId, cancellationToken);
        return user.IsStaff == isStaff ? user : throw new NotFoundException(nameof(User), userId);
    }

    /// <summary>409 Duplicated si el correo es de otra cuenta.</summary>
    public static async Task EnsureEmailIsFree(this IUserRepository users, string email, User? owner, CancellationToken cancellationToken)
    {
        if (await users.FindByEmail(User.NormalizeEmail(email), cancellationToken) is { } found && found.Id != owner?.Id)
        {
            throw new DuplicateEntryException(nameof(User));
        }
    }

    public static void EnsureIsNot(this User user, IUserContextProvider currentUser)
    {
        if (user.Id == currentUser.UserId)
        {
            throw new ConflictException(ComgasErrors.CannotDeactivateYourself, "Administrators cannot do this to their own account.");
        }
    }
}
