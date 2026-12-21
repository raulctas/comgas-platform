using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain.Users;

namespace Comgas.Infrastructure.Persistence.Seed;

/// <summary>
/// Quita a mano el doble factor de una cuenta (comgas.host disable-two-factor): por ejemplo, del administrador que lo
/// activó cuando era obligatorio, o de quien ha perdido el móvil. La cuenta vuelve a entrar solo con su contraseña.
/// </summary>
public sealed class ManualTwoFactorReset(IUnitOfWork unitOfWork, IUserRepository users)
{
    /// <summary>False si no lo tenía activado.</summary>
    public async Task<bool> DisableAsync(string email, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmail(User.NormalizeEmail(email), cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new InvalidOperationException("There is no active account with that email.");
        }

        if (!user.DisableTwoFactor())
        {
            return false;
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return true;
    }
}
