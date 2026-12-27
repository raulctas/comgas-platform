using Comgas.BuildingBlocks.Domain.Entities;

namespace Comgas.Domain.Users;

/// <summary>Punto de entrega que lleva un gestor (ManagerPickupPoints).</summary>
public sealed class ManagerPickupPoint : Entity
{
    /// <summary>Para EF Core.</summary>
    private ManagerPickupPoint()
    {
    }

    internal ManagerPickupPoint(Guid userId, Guid pickupPointId)
    {
        UserId = userId;
        PickupPointId = pickupPointId;
    }

    public Guid UserId { get; private set; }

    public Guid PickupPointId { get; private set; }
}
