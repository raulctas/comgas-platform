namespace Comgas.BuildingBlocks.Domain.Exceptions;

/// <summary>
/// Regla de negocio que depende del estado del recurso (un contrato suspendido no puede comprar): la API responde 409
/// con su código, en lugar del 400 de <see cref="ComgasException"/>.
/// </summary>
public sealed class ConflictException(ComgasErrorType errorType, string message, IReadOnlyDictionary<string, object?>? details = null)
    : ComgasException(errorType, message, details);
