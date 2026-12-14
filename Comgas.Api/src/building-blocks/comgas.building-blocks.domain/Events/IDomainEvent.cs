namespace Comgas.BuildingBlocks.Domain.Events;

public interface IDomainEvent
{
    DateTime OccurredAt { get; }

    /// <summary>
    /// true en los eventos que se despachan antes de guardar (nombres en gerundio, DOM-12);
    /// false en los que se despachan después, dentro de la misma transacción.
    /// </summary>
    bool IsEager { get; }
}
