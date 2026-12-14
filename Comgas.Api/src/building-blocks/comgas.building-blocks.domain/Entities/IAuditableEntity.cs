namespace Comgas.BuildingBlocks.Domain.Entities;

/// <summary>
/// Auditoría y borrado lógico. Toda entidad la tiene; solo la unidad de trabajo llama a los métodos Mark*.
/// </summary>
public interface IAuditableEntity : IEntity
{
    DateTime CreatedAt { get; }

    Guid? CreatedBy { get; }

    DateTime? UpdatedAt { get; }

    Guid? UpdatedBy { get; }

    DateTime? DeletedAt { get; }

    Guid? DeletedBy { get; }

    void MarkCreated(DateTime at, Guid? by);

    void MarkUpdated(DateTime at, Guid? by);

    void MarkDeleted(DateTime at, Guid? by);
}
