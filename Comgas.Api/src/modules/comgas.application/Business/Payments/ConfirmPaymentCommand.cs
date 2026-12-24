using Comgas.Application.Business.Orders;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;
using Comgas.Domain.PickupPoints;

namespace Comgas.Application.Business.Payments;

/// <summary>POST ~/payment-notifications: la notificación firmada de la pasarela, tal cual llega.</summary>
public sealed record ConfirmPaymentCommand(string Body, IReadOnlyDictionary<string, string> Headers) : Command;

/// <summary>
/// Comprueba la firma y guarda el resultado. Si se ha cobrado, el pedido pasa a Paid; si no, sigue en Placed y se puede
/// reintentar. Una notificación repetida no repite nada. Si el pedido ya estaba pagado (dos pagos a la vez) o cancelado, lo
/// apunta en sus notas para que el equipo devuelva el dinero.
/// </summary>
public sealed class ConfirmPaymentCommandHandler(
    IUnitOfWork unitOfWork,
    IPaymentGateway gateway,
    IPaymentRepository payments,
    IOrderRepository orders,
    IPickupPointRepository pickupPoints,
    PickupCodes pickupCodes,
    IDateTimeProvider clock) : CommandHandler<ConfirmPaymentCommand>(unitOfWork)
{
    public override async Task Handle(ConfirmPaymentCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var notification = gateway.ReadNotification(command.Body, command.Headers);
        var payment = await payments.GetById(notification.PaymentId, cancellationToken);
        if (!payment.Complete(notification.Succeeded, notification.Reference, notification.Amount, notification.Raw, clock.UtcNow))
        {
            return;
        }

        if (notification.Succeeded)
        {
            var order = await orders.GetById(payment.OrderId, cancellationToken);
            if (order.Status == OrderStatus.Placed)
            {
                order.MarkAsPaid(clock.UtcNow, await PickupFrom(order, cancellationToken), pickupCodes.Issue(order.ReservationCode), notification.Reference);
            }
            else
            {
                var reason = order.Status == OrderStatus.Cancelled ? "Se ha cobrado con el pedido ya cancelado" : "Se ha cobrado otra vez";
                order.AddNote($"{reason}: hay que devolver el pago {notification.Reference}.");
            }
        }

        await UnitOfWork.CommitAsync(cancellationToken);
    }

    private async Task<DateTime> PickupFrom(Order order, CancellationToken cancellationToken)
    {
        var point = await pickupPoints.GetById(order.PickupPointId, cancellationToken);
        var prepared = clock.UtcNow + PickupWindow.PreparationTime;
        return prepared + PickupWindow.UntilOpen(
            clock.ToBusinessTime(prepared),
            [.. point.OpeningHours.Select(hours => new OpeningHours(hours.WeekDay, hours.OpensAt, hours.ClosesAt))]);
    }
}
