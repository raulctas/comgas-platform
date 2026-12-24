using System.Globalization;
using System.Text.Json;
using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Contracts;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Contracts;
using Comgas.Domain.Emails;
using Comgas.Domain.Orders;
using Comgas.Domain.PickupPoints;
using Microsoft.Extensions.Options;

namespace Comgas.Application.Business.Orders.Events;

/// <summary>order.paid a quien paga y al titular, con el código de recogida.</summary>
public sealed class QueuePaidEmailWhenPaidOrderDomainEventHandler(IOrderRepository orders, IContractRepository contracts, OrderEmails emails)
    : DomainEventHandler<PaidOrderDomainEvent>
{
    public override async Task Handle(PaidOrderDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        var order = await orders.GetById(domainEvent.OrderId, cancellationToken);
        var contract = await contracts.GetById(order.ContractId, cancellationToken);
        await emails.Queue(order, EmailTemplateCode.OrderPaid, cancellationToken, new Dictionary<string, string>
        {
            ["amount"] = order.Total.Amount.ToString("0.00", CultureInfo.InvariantCulture),
            ["contractNumber"] = contract.Number.Value,
        });
    }
}

/// <summary>commercial.order_paid a la Dirección Comercial de COMGAS SURL, en español y con el QR, para confrontarlo en la entrega.</summary>
public sealed class QueueCommercialCopyWhenPaidOrderDomainEventHandler(
    IOrderRepository orders,
    IContractRepository contracts,
    IPickupPointRepository pickupPoints,
    IOutboxEmailRepository outboxEmails,
    IDateTimeProvider clock,
    IOptions<CommercialNotificationOptions> options) : DomainEventHandler<PaidOrderDomainEvent>
{
    public override async Task Handle(PaidOrderDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        var order = await orders.GetById(domainEvent.OrderId, cancellationToken);
        var contract = await contracts.GetById(order.ContractId, cancellationToken);
        var point = await pickupPoints.GetById(order.PickupPointId, cancellationToken);
        var templateData = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["reservationCode"] = order.ReservationCode.Value,
            ["contractNumber"] = contract.Number.Value,
            ["holderName"] = order.Holder.FullName,
            ["services"] = string.Join(", ", order.Lines.Select(line => $"{line.ItemsQuantity} × {line.ProductName}")),
            ["pickupPointName"] = point.Name,
            ["pickupFrom"] = OrderEmails.DescribeDate(clock.ToBusinessTime(order.PickupAvailableFrom!.Value), EmailLanguage.Spanish),
            ["amount"] = order.Total.Amount.ToString("0.00", CultureInfo.InvariantCulture),
            ["gatewayReference"] = domainEvent.PaymentReference,
        });
        foreach (var address in options.Value.CommercialAddresses)
        {
            outboxEmails.Insert(OutboxEmail.Queue(
                address,
                EmailTemplateCode.CommercialOrderPaid,
                EmailLanguage.Spanish,
                templateData,
                attachmentKind: PickupCodeAttachmentProvider.AttachmentKind));
        }
    }
}

/// <summary>order.cancelled a quien iba a pagar: ha pasado el plazo.</summary>
public sealed class QueueCancelledEmailWhenExpiredOrderDomainEventHandler(IOrderRepository orders, OrderEmails emails)
    : DomainEventHandler<ExpiredOrderDomainEvent>
{
    public override async Task Handle(ExpiredOrderDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        var order = await orders.GetById(domainEvent.OrderId, cancellationToken);
        var data = new Dictionary<string, string>
        {
            ["reason"] = order.LanguageCode == EmailLanguage.English ? "it was not paid within 24 hours" : "no se ha pagado en 24 horas",
            ["notCharged"] = "1",
        };
        await emails.Queue(order, EmailTemplateCode.OrderCancelled, cancellationToken, data, onlyPayer: true);
    }
}
