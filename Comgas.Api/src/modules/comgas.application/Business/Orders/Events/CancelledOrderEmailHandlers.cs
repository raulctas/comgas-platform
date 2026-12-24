using System.Globalization;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.Domain.Emails;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;

namespace Comgas.Application.Business.Orders.Events;

/// <summary>
/// order.cancelled a quien paga y al titular, para que no vaya a recogerlo; si no se había pagado, solo al primero. Sin el
/// motivo, que es interno.
/// </summary>
public sealed class QueueCancelledEmailWhenCancelledOrderDomainEventHandler(IOrderRepository orders, IPaymentRepository payments, OrderEmails emails)
    : DomainEventHandler<CancelledOrderDomainEvent>
{
    public override async Task Handle(CancelledOrderDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        var order = await orders.GetById(domainEvent.OrderId, cancellationToken);
        var refundable = (await payments.GetCharges(order.Id, cancellationToken)).Sum(charge => charge.RefundableAmount);
        await emails.Queue(order, EmailTemplateCode.OrderCancelled, cancellationToken, new Dictionary<string, string>
        {
            ["byTeam"] = "1",
            ["notCharged"] = domainEvent.WasPaid ? string.Empty : "1",
            ["refundAmount"] = refundable > 0 ? refundable.ToString("0.00", CultureInfo.InvariantCulture) : string.Empty,
        }, onlyPayer: !domainEvent.WasPaid);
    }
}

/// <summary>order.refunded a quien pagó, con el importe devuelto.</summary>
public sealed class QueueRefundedEmailWhenRefundedOrderDomainEventHandler(IOrderRepository orders, OrderEmails emails)
    : DomainEventHandler<RefundedOrderDomainEvent>
{
    public override async Task Handle(RefundedOrderDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        var order = await orders.GetById(domainEvent.OrderId, cancellationToken);
        await emails.Queue(order, EmailTemplateCode.OrderRefunded, cancellationToken, new Dictionary<string, string>
        {
            ["refundAmount"] = domainEvent.Amount.ToString("0.00", CultureInfo.InvariantCulture),
        }, onlyPayer: true);
    }
}
