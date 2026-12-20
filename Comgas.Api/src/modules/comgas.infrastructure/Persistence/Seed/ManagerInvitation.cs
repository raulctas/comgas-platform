using Comgas.Application.Business.Accounts;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Emails;
using Comgas.Domain.Users;

namespace Comgas.Infrastructure.Persistence.Seed;

/// <summary>
/// Gestor sin correo (comgas.host create-manager): lo crea y devuelve el enlace de 48 h para que cree su contraseña, que
/// la persona que lo ejecuta le hace llegar. Mientras el correo del dominio no funcione, es la forma de dar de alta un
/// gestor. Si el gestor ya existe y aún no ha creado la contraseña (por ejemplo, porque el enlace caducó), le da uno nuevo.
/// </summary>
public sealed class ManagerInvitation(IUnitOfWork unitOfWork, IUserRepository users, IAccountLinks links, IDateTimeProvider clock)
{
    public async Task<string> InviteAsync(string email, string fullName, CancellationToken cancellationToken)
    {
        var manager = await users.FindByEmail(User.NormalizeEmail(email), cancellationToken);
        if (manager is null)
        {
            manager = User.InviteStaff(email, fullName, AccountRole.Manager, EmailLanguage.Spanish);
            users.Insert(manager);
        }
        else if (manager.Role != AccountRole.Manager || !manager.IsActive || manager.PasswordHash is not null)
        {
            throw new InvalidOperationException("That user already exists and is not a manager waiting for a password.");
        }

        var token = manager.IssuePasswordToken(clock.UtcNow.Add(FirstAdministrator.LinkValidity));
        await unitOfWork.CommitAsync(cancellationToken);
        return links.PasswordUrl(manager.Email, token, isInvitation: true);
    }
}
