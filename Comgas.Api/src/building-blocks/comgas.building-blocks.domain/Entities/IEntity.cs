namespace Comgas.BuildingBlocks.Domain.Entities;

/// <summary>Lo que cualquier entidad ofrece sin conocer el tipo de su identificador.</summary>
public interface IEntity
{
    bool Deleted { get; }

    void Delete();
}
