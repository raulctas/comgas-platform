using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.Domain.Emails;
using Comgas.Domain.Orders;

namespace Comgas.Application.Business.Orders.Events;

/// <summary>
/// Un correo por cada cambio de estado del gestor: en almacén, listo para recoger o con una incidencia. El motivo de la
/// incidencia es interno y no se envía.
/// </summary>
public sealed class QueueStatusEmailWhenChangedOrderStatusDomainEventHandler(IOrderRepository orders, OrderEmails emails)
    : DomainEventHandler<ChangedOrderStatusDomainEvent>
{
    public override async Task Handle(ChangedOrderStatusDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        var template = domainEvent.Status switch
        {
            OrderStatus.InWarehouse => EmailTemplateCode.OrderInWarehouse,
            OrderStatus.ReadyForPickup => EmailTemplateCode.OrderReadyForPickup,
            _ => EmailTemplateCode.OrderIncident,
        };
        await emails.Queue(await orders.GetById(domainEvent.OrderId, cancellationToken), template, cancellationToken);
    }
}

/// <summary>order.not_collected: el pedido lleva 72 horas esperando.</summary>
public sealed class QueueNotCollectedEmailWhenNotCollectedOrderDomainEventHandler(IOrderRepository orders, OrderEmails emails)
    : DomainEventHandler<NotCollectedOrderDomainEvent>
{
    public override async Task Handle(NotCollectedOrderDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        await emails.Queue(await orders.GetById(domainEvent.OrderId, cancellationToken), EmailTemplateCode.OrderNotCollected, cancellationToken);
    }
}
