namespace Comgas.BuildingBlocks.Domain.Exceptions;

/// <summary>El rol no permite la acción: la API responde 403. Un recurso ajeno es NotFoundException.</summary>
public sealed class ForbiddenException() : Exception("The current user is not allowed to perform this action.");
