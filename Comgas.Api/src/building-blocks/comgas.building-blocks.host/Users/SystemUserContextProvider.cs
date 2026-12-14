using Comgas.BuildingBlocks.Application.Users;

namespace Comgas.BuildingBlocks.Host.Users;

/// <summary>
/// Sin usuario: lo que hace el sistema (el worker, la notificación de la pasarela). La auditoría queda con el usuario a
/// NULL. La API lo cambia por el usuario de la sesión cuando la haya (F2-03).
/// </summary>
public sealed class SystemUserContextProvider : IUserContextProvider
{
    public Guid? UserId => null;

    public UserRole? Role => null;

    public bool IsAuthenticated => false;

    public Guid GetRequiredUserId() => throw new UnauthenticatedException();
}
