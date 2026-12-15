using Comgas.Application.Business.Accounts;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Emails;
using Comgas.Domain.Users;
using Comgas.Infrastructure.Persistence.Development;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Comgas.Infrastructure.Persistence.Seed;

/// <summary>
/// Primer administrador (Seed:AdministratorEmail): se le invita como a cualquier gestor, con un enlace de 48 h para
/// crear su contraseña. Solo si no hay ningún administrador; sin la dirección configurada no hace nada.
/// </summary>
public sealed class AdministratorInvitation(
    IUnitOfWork unitOfWork,
    IUserRepository users,
    IOutboxEmailRepository outboxEmails,
    IAccountLinks accountLinks,
    IDateTimeProvider clock,
    IOptions<SeedOptions> options,
    ILogger<AdministratorInvitation> logger) : IDevelopmentData
{
    private static readonly Action<ILogger, string, Exception?> Invited = LoggerMessage.Define<string>(
        LogLevel.Information, new EventId(1, nameof(Invited)), "First administrator invited: {Email}");

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        if (options.Value.AdministratorEmail is not { Length: > 0 } email || await users.AnyAdministrator(cancellationToken))
        {
            return;
        }

        var administrator = User.InviteStaff(email, options.Value.AdministratorName, AccountRole.Administrator, EmailLanguage.Spanish);
        users.Insert(administrator);
        StaffInvitation.Queue(administrator, outboxEmails, accountLinks, clock);
        await unitOfWork.CommitAsync(cancellationToken);
        Invited(logger, email, null);
    }
}

/// <summary>Sección Seed: el primer administrador.</summary>
public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public string? AdministratorEmail { get; init; }

    public string AdministratorName { get; init; } = "Administrador";
}
