using Comgas.BuildingBlocks.Domain.Exceptions;

namespace Comgas.Domain;

/// <summary>Códigos de error de negocio de Comgas (DOM-14). La API los devuelve como code en Problem Details.</summary>
public static class ComgasErrors
{
    public static readonly ComgasErrorType OutboxEmailNotFailed = new(nameof(OutboxEmailNotFailed));
}
