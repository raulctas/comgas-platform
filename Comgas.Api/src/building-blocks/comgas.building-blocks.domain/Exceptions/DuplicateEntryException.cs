namespace Comgas.BuildingBlocks.Domain.Exceptions;

/// <summary>Ya existe un registro activo con esa clave única: la API responde 409 Duplicated.</summary>
public sealed class DuplicateEntryException(string entityName) : Exception($"A {entityName} with the same unique values already exists.")
{
    public string EntityName { get; } = entityName;
}
