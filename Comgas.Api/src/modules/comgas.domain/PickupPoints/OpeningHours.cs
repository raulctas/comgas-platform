using Comgas.BuildingBlocks.Domain.Entities;

namespace Comgas.Domain.PickupPoints;

/// <summary>Horario de un día de la semana, en hora de Cuba. Un día sin horario es un día cerrado.</summary>
public sealed record OpeningHours(WeekDay WeekDay, TimeOnly OpensAt, TimeOnly ClosesAt);

/// <summary>Fila de horario de un punto (PickupPointOpeningHours).</summary>
public sealed class PickupPointOpeningHour : Entity
{
    /// <summary>Para EF Core.</summary>
    private PickupPointOpeningHour()
    {
    }

    internal PickupPointOpeningHour(Guid pickupPointId, OpeningHours hours)
    {
        PickupPointId = pickupPointId;
        WeekDay = hours.WeekDay;
        OpensAt = hours.OpensAt;
        ClosesAt = hours.ClosesAt;
    }

    public Guid PickupPointId { get; private set; }

    public WeekDay WeekDay { get; private set; }

    public TimeOnly OpensAt { get; private set; }

    public TimeOnly ClosesAt { get; private set; }
}

/// <summary>Producto que ofrece un punto (PickupPointProducts).</summary>
public sealed class PickupPointProduct : Entity
{
    /// <summary>Para EF Core.</summary>
    private PickupPointProduct()
    {
    }

    internal PickupPointProduct(Guid pickupPointId, Guid productId)
    {
        PickupPointId = pickupPointId;
        ProductId = productId;
    }

    public Guid PickupPointId { get; private set; }

    public Guid ProductId { get; private set; }
}
