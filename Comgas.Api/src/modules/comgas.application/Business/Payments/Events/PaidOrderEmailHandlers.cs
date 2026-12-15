using System.Globalization;
using System.Text.Json;
using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Contracts;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Contracts;
using Comgas.Domain.Emails;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;
using Comgas.Domain.Products;
using Microsoft.Extensions.Options;

namespace Comgas.Application.Business.Payments.Events;

/// <summary>Datos comunes de los correos de un pedido pagado.</summary>
public sealed class PaidOrderEmailData(ICatalogReadRepository catalog, IContractRepository contracts, IOrderLinks links, IDateTimeProvider clock)
{
    /// <summary>Tipo de adjunto: el QR de recogida como imagen incrustada (cid:qr).</summary>
    public const string PickupQrAttachment = "pickup-qr";

    public async Task<Dictionary<string, string>> For(Order order, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(order);
        var contract = await contracts.GetById(order.ContractId, cancellationToken);
        var point = await catalog.FindPickupPoint(order.PickupPointId, cancellationToken);
        var culture = CultureInfo.GetCultureInfo(order.LanguageCode);
        var from = order.PickupAvailableFrom is null ? string.Empty : TimeZoneInfo.ConvertTimeFromUtc(order.PickupAvailableFrom.Value, clock.BusinessTimeZone).ToString("f", culture);
        var hours = point is null ? string.Empty : string.Join(", ", point.OpeningHours.Select(day => $"{culture.DateTimeFormat.GetDayName(ToDayOfWeek(day.WeekDay))} {day.OpensAt}-{day.ClosesAt}"));
        var refills = order.Lines.Where(line => line.ProductType == ProductType.Refill).Sum(line => line.ItemsQuantity);
        return new Dictionary<string, string>
        {
            ["reservationCode"] = order.ReservationCode.Value,
            ["payerName"] = order.Payer.FullName,
            ["holderName"] = contract.HolderMaskedName,
            ["contractNumber"] = contract.Number.Value,
            ["amount"] = order.Total.Amount.ToString("0.00", CultureInfo.InvariantCulture),
            ["services"] = string.Join(", ", order.Lines.Select(line => $"{line.ItemsQuantity} x {line.ProductName}")),
            ["pickupPointName"] = point?.Name ?? string.Empty,
            ["pickupPointAddress"] = point?.Address ?? string.Empty,
            ["pickupPointPhone"] = point?.Phone ?? string.Empty,
            ["municipality"] = point?.MunicipalityName ?? string.Empty,
            ["pickupFrom"] = from,
            ["openingHours"] = hours,
            ["verificationCode"] = order.PickupVerificationCode ?? string.Empty,
            ["emptyCylinders"] = refills > 0 ? refills.ToString(CultureInfo.InvariantCulture) : string.Empty,
            ["orderUrl"] = links.TrackingUrl(order),
        };
    }

    private static DayOfWeek ToDayOfWeek(Domain.PickupPoints.WeekDay day) => day == Domain.PickupPoints.WeekDay.Sunday ? DayOfWeek.Sunday : (DayOfWeek)(int)day;
}

/// <summary>order.paid al pagador, con copia al titular si su correo es distinto, con el QR incrustado.</summary>
public sealed class QueuePaidOrderEmailWhenPaidOrderDomainEventHandler(IOrderRepository orders, IOutboxEmailRepository outboxEmails, PaidOrderEmailData emailData)
    : DomainEventHandler<PaidOrderDomainEvent>
{
    public override async Task Handle(PaidOrderDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        var order = await orders.GetById(domainEvent.OrderId, cancellationToken);
        var data = JsonSerializer.Serialize(await emailData.For(order, cancellationToken));
        outboxEmails.Insert(OutboxEmail.Queue(order.Payer.Email, EmailTemplateCode.OrderPaid, order.LanguageCode, data, attachmentKind: PaidOrderEmailData.PickupQrAttachment));
        if (!string.Equals(order.Holder.Email, order.Payer.Email, StringComparison.OrdinalIgnoreCase))
        {
            outboxEmails.Insert(OutboxEmail.Queue(order.Holder.Email, EmailTemplateCode.OrderPaid, order.LanguageCode, data, attachmentKind: PaidOrderEmailData.PickupQrAttachment));
        }
    }
}

/// <summary>commercial.order_paid a la Dirección Comercial de COMGAS SURL, con el mismo QR, para confrontarlo en la entrega.</summary>
public sealed class QueueCommercialOrderCopyWhenPaidOrderDomainEventHandler(
    IOrderRepository orders,
    IPaymentRepository payments,
    IOutboxEmailRepository outboxEmails,
    PaidOrderEmailData emailData,
    IOptions<CommercialNotificationOptions> options) : DomainEventHandler<PaidOrderDomainEvent>
{
    public override async Task Handle(PaidOrderDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        var order = await orders.GetById(domainEvent.OrderId, cancellationToken);
        var values = await emailData.For(order, cancellationToken);
        values["gatewayReference"] = await payments.FindSucceededReference(order.Id, cancellationToken) ?? string.Empty;
        values["holderName"] = order.Holder.FullName;
        var data = JsonSerializer.Serialize(values);
        foreach (var address in options.Value.CommercialAddresses)
        {
            outboxEmails.Insert(OutboxEmail.Queue(address, EmailTemplateCode.CommercialOrderPaid, EmailLanguage.Spanish, data, attachmentKind: PaidOrderEmailData.PickupQrAttachment));
        }
    }
}
