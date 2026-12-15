using Comgas.BuildingBlocks.Domain.Entities;

namespace Comgas.Domain.Locations;

/// <summary>
/// Municipio de Cuba. Todos nacen sin servicio; tener servicio es estar activo y tener al menos un punto de entrega activo.
/// </summary>
public sealed class Municipality : AggregateRoot
{
    public const int NameMaxLength = 60;

    /// <summary>Para EF Core.</summary>
    private Municipality()
    {
        Name = string.Empty;
    }

    public Municipality(Guid id, Guid provinceId, string name)
        : base(id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ProvinceId = provinceId;
        Name = name;
    }

    public Guid ProvinceId { get; private set; }

    public string Name { get; private set; }

    public bool IsActive { get; private set; }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;
}
