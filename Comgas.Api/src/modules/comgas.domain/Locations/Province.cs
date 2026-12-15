using Comgas.BuildingBlocks.Domain.Entities;

namespace Comgas.Domain.Locations;

/// <summary>Provincia de Cuba (y el municipio especial Isla de la Juventud). Catálogo fijo, sembrado en las migraciones.</summary>
public sealed class Province : AggregateRoot
{
    public const int NameMaxLength = 60;

    /// <summary>Para EF Core.</summary>
    private Province()
    {
        Name = string.Empty;
    }

    public Province(Guid id, string name)
        : base(id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
        IsActive = true;
    }

    public string Name { get; private set; }

    public bool IsActive { get; private set; }
}
