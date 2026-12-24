using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain.Users;

namespace Comgas.Infrastructure.Persistence.Seed;

/// <summary>
/// Cambia a mano el correo con el que entra una cuenta (comgas.host change-email). Conserva su contraseña y lo que ya ha
/// hecho.
/// </summary>
public sealed class ManualEmailChange(IUnitOfWork unitOfWork, IUserRepository users)
{
    /// <returns>Si hay que confirmar el correo nuevo: es de un cliente.</returns>
    public async Task<bool> ChangeAsync(string email, string newEmail, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmail(User.NormalizeEmail(email), cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new InvalidOperationException("There is no active account with that email.");
        }

        if (await users.FindByEmail(User.NormalizeEmail(newEmail), cancellationToken) is not null)
        {
            throw new InvalidOperationException("The new email already belongs to an account.");
        }

        user.ChangeEmail(newEmail);
        await unitOfWork.CommitAsync(cancellationToken);
        return !user.IsStaff;
    }
}
