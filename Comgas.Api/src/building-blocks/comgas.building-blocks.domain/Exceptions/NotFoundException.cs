namespace Comgas.BuildingBlocks.Domain.Exceptions;

/// <summary>No existe o está borrado: la API responde 404. También para un recurso ajeno, para no revelar que existe.</summary>
public sealed class NotFoundException(string entityName, object key) : Exception($"{entityName} {key} was not found.")
{
    public string EntityName { get; } = entityName;

    public object Key { get; } = key;
}
