using System.Text.Json;
using Comgas.Application.Business.Payments.Events;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.Domain.Emails;
using Comgas.Domain.Orders;

namespace Comgas.Application.Business.Orders;

/// <summary>
/// Un correo por cambio de estado (pestaña Correos): en almacén, listo para recoger (con el QR), entregado, incidencia y
/// cancelado. Al pagador, con copia al titular si su correo es distinto.
/// </summary>
public sealed class QueueStatusEmailWhenChangedOrderStatusDomainEventHandler(IOrderRepository orders, IOutboxEmailRepository outboxEmails, PaidOrderEmailData emailData)
    : DomainEventHandler<ChangedOrderStatusDomainEvent>
{
    public override async Task Handle(ChangedOrderStatusDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        var template = domainEvent.To switch
        {
            OrderStatus.InWarehouse => EmailTemplateCode.OrderInWarehouse,
            OrderStatus.ReadyForPickup => EmailTemplateCode.OrderReadyForPickup,
            OrderStatus.Delivered => EmailTemplateCode.OrderDelivered,
            OrderStatus.Incident => EmailTemplateCode.OrderIncident,
            OrderStatus.Cancelled => EmailTemplateCode.OrderCancelled,
            _ => null,
        };
        if (template is null)
        {
            return;
        }

        var order = await orders.GetById(domainEvent.OrderId, cancellationToken);
        var data = await emailData.For(order, cancellationToken);
        data["reason"] = domainEvent.Note ?? string.Empty;
        data["noRefund"] = domainEvent.From == OrderStatus.Placed ? string.Empty : "1";
        data["deliveredOn"] = order.DeliveredAt?.ToString("d", System.Globalization.CultureInfo.GetCultureInfo(order.LanguageCode)) ?? string.Empty;
        data["collectedBy"] = order.Holder.FullName;
        var attachment = domainEvent.To == OrderStatus.ReadyForPickup ? PaidOrderEmailData.PickupQrAttachment : null;
        Queue(order, template, JsonSerializer.Serialize(data), attachment);
    }

    private void Queue(Order order, string template, string data, string? attachment)
    {
        outboxEmails.Insert(OutboxEmail.Queue(order.Payer.Email, template, order.LanguageCode, data, attachmentKind: attachment));
        if (!string.Equals(order.Holder.Email, order.Payer.Email, StringComparison.OrdinalIgnoreCase))
        {
            outboxEmails.Insert(OutboxEmail.Queue(order.Holder.Email, template, order.LanguageCode, data, attachmentKind: attachment));
        }
    }
}

/// <summary>order.not_collected al titular, con copia al pagador, con el QR y el teléfono del punto.</summary>
public sealed class QueueNotCollectedEmailWhenNotCollectedOrderDomainEventHandler(IOrderRepository orders, IOutboxEmailRepository outboxEmails, PaidOrderEmailData emailData)
    : DomainEventHandler<NotCollectedOrderDomainEvent>
{
    public override async Task Handle(NotCollectedOrderDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        var order = await orders.GetById(domainEvent.OrderId, cancellationToken);
        var values = await emailData.For(order, cancellationToken);
        values["holderName"] = order.Holder.FullName;
        values["pickupPointPhone"] = values.GetValueOrDefault("pickupPointPhone", string.Empty);
        var data = JsonSerializer.Serialize(values);
        outboxEmails.Insert(OutboxEmail.Queue(order.Holder.Email, EmailTemplateCode.OrderNotCollected, order.LanguageCode, data, attachmentKind: PaidOrderEmailData.PickupQrAttachment));
        if (!string.Equals(order.Holder.Email, order.Payer.Email, StringComparison.OrdinalIgnoreCase))
        {
            outboxEmails.Insert(OutboxEmail.Queue(order.Payer.Email, EmailTemplateCode.OrderNotCollected, order.LanguageCode, data, attachmentKind: PaidOrderEmailData.PickupQrAttachment));
        }
    }
}
