namespace Comgas.BuildingBlocks.Application.Behaviors;

/// <summary>Dónde se guardan las claves de idempotencia procesadas. Lo implementa la infraestructura.</summary>
public interface IIdempotencyStore
{
    Task<IdempotencyRecord?> Find(Guid key, CancellationToken cancellationToken);

    Task Save(IdempotencyRecord record, CancellationToken cancellationToken);
}

/// <param name="Key">Clave de idempotencia que envió la web.</param>
/// <param name="RequestType">Tipo completo del command.</param>
/// <param name="ResultJson">Resultado serializado, o null si el command no devuelve nada.</param>
/// <param name="CreatedAt">Cuándo se procesó, para purgar las antiguas.</param>
public sealed record IdempotencyRecord(Guid Key, string RequestType, string? ResultJson, DateTime CreatedAt);
