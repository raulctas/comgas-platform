using Comgas.Application.Business.Accounts;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Emails;
using Comgas.Domain.Users;

namespace Comgas.Infrastructure.Persistence.Seed;

/// <summary>
/// Primer administrador sin correo (comgas.host create-admin): lo crea y devuelve el enlace de 48 h para que cree su
/// contraseña, que la persona que lo ejecuta le hace llegar. Si ya hay un administrador, solo vuelve a dar el enlace a
/// ese mismo administrador mientras no haya creado la contraseña (por ejemplo, si el enlace caducó). Los demás gestores
/// se invitan desde el panel.
/// </summary>
public sealed class FirstAdministrator(IUnitOfWork unitOfWork, IUserRepository users, IAccountLinks links, IDateTimeProvider clock)
{
    public static readonly TimeSpan LinkValidity = TimeSpan.FromHours(48);

    public async Task<string> InviteAsync(string email, string fullName, CancellationToken cancellationToken)
    {
        var administrator = await users.FindByEmail(User.NormalizeEmail(email), cancellationToken);
        if (administrator is null)
        {
            if (await users.AnyAdministrator(cancellationToken))
            {
                throw new InvalidOperationException("There is already an administrator: invite the rest from the panel.");
            }

            administrator = User.InviteStaff(email, fullName, AccountRole.Administrator, EmailLanguage.Spanish);
            users.Insert(administrator);
        }
        else if (administrator.Role != AccountRole.Administrator || !administrator.IsActive || administrator.PasswordHash is not null)
        {
            throw new InvalidOperationException("That user already exists and is not an administrator waiting for a password.");
        }

        var token = administrator.IssuePasswordToken(clock.UtcNow.Add(LinkValidity));
        await unitOfWork.CommitAsync(cancellationToken);
        return links.PasswordUrl(administrator.Email, token, isInvitation: true);
    }
}
