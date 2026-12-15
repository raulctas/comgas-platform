namespace Comgas.BuildingBlocks.Domain.Exceptions;

/// <summary>
/// No existe o está borrado: la API responde 404, con code NotFound o, si se indica, uno de negocio (ContractNotFound).
/// También para un recurso ajeno, para no revelar que existe.
/// </summary>
public sealed class NotFoundException(string entityName, object key, ComgasErrorType? errorType = null) : Exception($"{entityName} {key} was not found.")
{
    public string EntityName { get; } = entityName;

    public object Key { get; } = key;

    /// <summary>Código de negocio del 404; null para el genérico NotFound.</summary>
    public ComgasErrorType? ErrorType { get; } = errorType;
}
