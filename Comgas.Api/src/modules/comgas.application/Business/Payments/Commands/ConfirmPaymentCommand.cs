using System.Text.Json;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Emails;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;
using Comgas.Domain.PickupPoints;

namespace Comgas.Application.Business.Payments.Commands;

/// <summary>POST ~/payment-notifications: la notificación firmada de la pasarela, tal cual llega.</summary>
public sealed record ConfirmPaymentCommand(string Body, IReadOnlyDictionary<string, string> Headers) : Command;

/// <summary>
/// Verifica la firma. Cobrado: marca el pago y el pedido como pagados (QR, recogida y seguimiento). Rechazado: marca el
/// pago como fallido y deja en cola order.payment_failed. Una notificación repetida no repite efectos (CON-07).
/// </summary>
public sealed class ConfirmPaymentCommandHandler(
    IUnitOfWork unitOfWork,
    IPaymentGateway gateway,
    IPaymentRepository payments,
    IOrderRepository orders,
    IPickupPointRepository pickupPoints,
    IOutboxEmailRepository outboxEmails,
    ISecretProtector protector,
    IOrderLinks links,
    IDateTimeProvider clock) : CommandHandler<ConfirmPaymentCommand>(unitOfWork)
{
    public override async Task Handle(ConfirmPaymentCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var notification = gateway.ReadNotification(command.Body, command.Headers);
        var payment = await payments.FindById(notification.PaymentId, cancellationToken) ?? throw new NotFoundException("Payment", notification.PaymentId);
        var order = await orders.GetById(payment.OrderId, cancellationToken);
        if (notification.Succeeded)
        {
            if (!payment.Succeed(notification.ProviderReference, notification.Amount, notification.Raw, clock.UtcNow) || order.Status != OrderStatus.Placed)
            {
                await UnitOfWork.CommitAsync(cancellationToken);
                return;
            }

            var point = await pickupPoints.GetById(order.PickupPointId, cancellationToken);
            var code = PickupCode.Generate(order.ReservationCode);
            var (availableFrom, followUpAt) = PickupWindowCalculator.Calculate(clock.UtcNow, point.OpeningHours, clock.BusinessTimeZone);
            order.MarkAsPaid(clock.UtcNow, protector.Protect(code.Content), code.VerificationCode, availableFrom, followUpAt);
        }
        else if (payment.Fail(notification.ProviderReference, notification.Raw, clock.UtcNow))
        {
            var data = new Dictionary<string, string>
            {
                ["payerName"] = order.Payer.FullName,
                ["reservationCode"] = order.ReservationCode.Value,
                ["orderUrl"] = links.TrackingUrl(order),
            };
            outboxEmails.Insert(OutboxEmail.Queue(order.Payer.Email, EmailTemplateCode.OrderPaymentFailed, order.LanguageCode, JsonSerializer.Serialize(data)));
        }

        await UnitOfWork.CommitAsync(cancellationToken);
    }
}
