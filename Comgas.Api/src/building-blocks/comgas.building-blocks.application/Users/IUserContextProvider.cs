namespace Comgas.BuildingBlocks.Application.Users;

/// <summary>Quién hace la petición. Contratarse y comprar no exigen sesión, así que puede no haber usuario.</summary>
public interface IUserContextProvider
{
    Guid? UserId { get; }

    UserRole? Role { get; }

    bool IsAuthenticated { get; }

    /// <summary>Lanza UnauthenticatedException (401) si no hay sesión.</summary>
    Guid GetRequiredUserId();
}
