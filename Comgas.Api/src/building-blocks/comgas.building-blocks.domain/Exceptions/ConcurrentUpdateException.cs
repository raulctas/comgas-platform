namespace Comgas.BuildingBlocks.Domain.Exceptions;

/// <summary>Otro usuario cambió el agregado mientras tanto: la API responde 409.</summary>
public sealed class ConcurrentUpdateException(string entityName, object key)
    : Exception($"{entityName} {key} was changed by someone else.")
{
    public string EntityName { get; } = entityName;

    public object Key { get; } = key;
}
