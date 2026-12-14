namespace Comgas.BuildingBlocks.Application.Users;

/// <summary>Hace falta iniciar sesión: la API responde 401.</summary>
public sealed class UnauthenticatedException() : Exception("A signed-in user is required.");
