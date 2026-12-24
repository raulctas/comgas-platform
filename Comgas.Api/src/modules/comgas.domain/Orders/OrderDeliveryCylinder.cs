using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.Domain.Cylinders;

namespace Comgas.Domain.Orders;

/// <summary>Un cilindro que cambió de manos al entregar el pedido, con su número y su peso de ese día.</summary>
public sealed class OrderDeliveryCylinder : Entity
{
    /// <summary>Para EF Core.</summary>
    private OrderDeliveryCylinder()
    {
        SerialNumber = string.Empty;
    }

    internal OrderDeliveryCylinder(Guid orderId, Cylinder cylinder, DeliveryCylinderDirection direction, decimal? grossWeightKilograms)
    {
        OrderId = orderId;
        CylinderId = cylinder.Id;
        SerialNumber = cylinder.SerialNumber;
        Direction = direction;
        GrossWeightKilograms = grossWeightKilograms;
        NetWeightKilograms = grossWeightKilograms - cylinder.TareWeightKilograms;
    }

    public Guid OrderId { get; private set; }

    public Guid CylinderId { get; private set; }

    public string SerialNumber { get; private set; }

    public DeliveryCylinderDirection Direction { get; private set; }

    /// <summary>Lo que marcó la báscula; los vacíos no se pesan.</summary>
    public decimal? GrossWeightKilograms { get; private set; }

    /// <summary>El gas: peso en la báscula menos la tara.</summary>
    public decimal? NetWeightKilograms { get; private set; }
}
