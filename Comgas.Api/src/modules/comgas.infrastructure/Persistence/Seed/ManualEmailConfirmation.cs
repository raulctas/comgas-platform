using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain.Users;

namespace Comgas.Infrastructure.Persistence.Seed;

/// <summary>
/// Confirma a mano el correo de un cliente (comgas.host confirm-email). Mientras el correo del dominio no funcione, el
/// enlace de confirmación no llega: quien administra el servidor comprueba el correo por otra vía y lo confirma así.
/// </summary>
public sealed class ManualEmailConfirmation(IUnitOfWork unitOfWork, IUserRepository users)
{
    /// <summary>False si ya estaba confirmado.</summary>
    public async Task<bool> ConfirmAsync(string email, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmail(User.NormalizeEmail(email), cancellationToken);
        if (user is null || user.Role != AccountRole.Customer || !user.IsActive)
        {
            throw new InvalidOperationException("There is no active customer with that email.");
        }

        if (user.IsEmailConfirmed)
        {
            return false;
        }

        user.MarkEmailConfirmed();
        await unitOfWork.CommitAsync(cancellationToken);
        return true;
    }
}
