using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain;
using Comgas.Domain.Orders;
using Comgas.Domain.Sales;

namespace Comgas.Application.Business.Sales.Events;

/// <summary>
/// Descuenta del cupo lo que se compra, en la misma transacción que guarda el pedido: si no queda bastante, el pedido no
/// se crea (409 ProductSoldOut).
/// </summary>
public sealed class TakeQuotaWhenPlacedOrderDomainEventHandler(IOrderRepository orders, ISalesQuotaRepository quotas)
    : DomainEventHandler<PlacedOrderDomainEvent>
{
    public override async Task Handle(PlacedOrderDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        var order = await orders.GetById(domainEvent.OrderId, cancellationToken);
        foreach (var (productId, quantity) in OrderQuota.Of(order))
        {
            if (!await quotas.TryTake(order.PickupPointId, productId, quantity, cancellationToken))
            {
                throw new ConflictException(
                    ComgasErrors.ProductSoldOut,
                    "The pickup point has not that many items left.",
                    new Dictionary<string, object?> { ["productId"] = productId });
            }
        }
    }
}

/// <summary>Nadie lo pagó a tiempo: lo reservado vuelve al cupo.</summary>
public sealed class GiveBackQuotaWhenExpiredOrderDomainEventHandler(IOrderRepository orders, ISalesQuotaRepository quotas)
    : DomainEventHandler<ExpiredOrderDomainEvent>
{
    public override Task Handle(ExpiredOrderDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        return OrderQuota.GiveBack(domainEvent.OrderId, orders, quotas, cancellationToken);
    }
}

/// <summary>El equipo lo ha cancelado sin entregarlo: vuelve al cupo.</summary>
public sealed class GiveBackQuotaWhenCancelledOrderDomainEventHandler(IOrderRepository orders, ISalesQuotaRepository quotas)
    : DomainEventHandler<CancelledOrderDomainEvent>
{
    public override Task Handle(CancelledOrderDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        return OrderQuota.GiveBack(domainEvent.OrderId, orders, quotas, cancellationToken);
    }
}

internal static class OrderQuota
{
    /// <summary>Unidades por producto, siempre en el mismo orden: así dos pedidos a la vez no se bloquean entre sí.</summary>
    public static IEnumerable<(Guid ProductId, int Quantity)> Of(Order order) =>
        order.Lines.GroupBy(line => line.ProductId).OrderBy(lines => lines.Key)
            .Select(lines => (lines.Key, lines.Sum(line => line.ItemsQuantity)));

    public static async Task GiveBack(Guid orderId, IOrderRepository orders, ISalesQuotaRepository quotas, CancellationToken cancellationToken)
    {
        var order = await orders.GetById(orderId, cancellationToken);
        if (!order.HoldsQuota)
        {
            return;
        }

        foreach (var (productId, quantity) in Of(order))
        {
            await quotas.GiveBack(order.PickupPointId, productId, quantity, cancellationToken);
        }
    }
}
