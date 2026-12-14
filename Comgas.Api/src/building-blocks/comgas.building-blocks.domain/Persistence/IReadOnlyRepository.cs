namespace Comgas.BuildingBlocks.Domain.Persistence;

/// <summary>Marca los repositorios de vistas y consultas, que leen sin seguimiento de cambios (PER-02).</summary>
#pragma warning disable CA1040 // Interfaz marcadora a propósito: la usan el registro y los tests de arquitectura.
public interface IReadOnlyRepository;
#pragma warning restore CA1040
