namespace Comgas.BuildingBlocks.Domain.Persistence;

public interface IUnitOfWork
{
    /// <summary>Despacha los eventos, rellena la auditoría y guarda todo en una transacción.</summary>
    Task CommitAsync(CancellationToken cancellationToken);
}
