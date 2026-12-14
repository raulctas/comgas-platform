namespace Comgas.BuildingBlocks.Domain.Entities;

/// <summary>Token de concurrencia optimista (Order). La unidad de trabajo lo incrementa en cada cambio.</summary>
public interface IHasRowVersion
{
    int RowVersion { get; }
}
