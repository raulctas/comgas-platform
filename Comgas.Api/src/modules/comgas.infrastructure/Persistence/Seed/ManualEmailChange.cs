using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain.Users;

namespace Comgas.Infrastructure.Persistence.Seed;

/// <summary>
/// Cambia a mano el correo con el que entra un gestor o un administrador (comgas.host change-email). Conserva la cuenta:
/// su contraseña y lo que ya ha hecho.
/// </summary>
public sealed class ManualEmailChange(IUnitOfWork unitOfWork, IUserRepository users)
{
    public async Task ChangeAsync(string email, string newEmail, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmail(User.NormalizeEmail(email), cancellationToken);
        if (user is null || !user.IsActive || !user.IsStaff)
        {
            throw new InvalidOperationException("There is no active manager or administrator with that email.");
        }

        if (await users.FindByEmail(User.NormalizeEmail(newEmail), cancellationToken) is not null)
        {
            throw new InvalidOperationException("The new email already belongs to an account.");
        }

        user.ChangeStaffEmail(newEmail);
        await unitOfWork.CommitAsync(cancellationToken);
    }
}
