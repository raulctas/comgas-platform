using System.Globalization;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Emails;
using Comgas.Domain.Orders;

namespace Comgas.Application.Business.Orders.Events;

/// <summary>order.delivered a quien paga y al titular, con los cilindros y el peso comprobado.</summary>
public sealed class QueueDeliveredEmailWhenDeliveredOrderDomainEventHandler(IOrderRepository orders, OrderEmails emails, IDateTimeProvider clock)
    : DomainEventHandler<DeliveredOrderDomainEvent>
{
    public override async Task Handle(DeliveredOrderDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        var order = await orders.GetById(domainEvent.OrderId, cancellationToken);
        var culture = CultureInfo.GetCultureInfo(order.LanguageCode);
        var delivered = order.DeliveryCylinders.Where(item => item.Direction == DeliveryCylinderDirection.Delivered).ToList();
        await emails.Queue(order, EmailTemplateCode.OrderDelivered, cancellationToken, new Dictionary<string, string>
        {
            ["deliveredOn"] = OrderEmails.DescribeDate(clock.ToBusinessTime(domainEvent.OccurredAt), order.LanguageCode),
            ["cylinders"] = string.Join("; ", delivered.Select(item => $"{item.SerialNumber} ({item.NetWeightKilograms!.Value.ToString("0.0#", culture)} kg)")),
        });
    }
}
