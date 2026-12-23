using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;

namespace Comgas.Application.Business.Payments;

/// <summary>POST ~/payment-notifications: la notificación firmada de la pasarela, tal cual llega.</summary>
public sealed record ConfirmPaymentCommand(string Body, IReadOnlyDictionary<string, string> Headers) : Command;

/// <summary>
/// Comprueba la firma y guarda el resultado. Si se ha cobrado, el pedido pasa a Paid; si no, sigue en Placed y se puede
/// reintentar. Una notificación repetida no repite nada. Si el pedido ya estaba pagado (dos pagos a la vez), lo apunta en
/// sus notas para que el equipo devuelva el segundo.
/// </summary>
public sealed class ConfirmPaymentCommandHandler(
    IUnitOfWork unitOfWork,
    IPaymentGateway gateway,
    IPaymentRepository payments,
    IOrderRepository orders,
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
                order.MarkAsPaid(clock.UtcNow);
            }
            else
            {
                order.AddNote($"Se ha cobrado otra vez: hay que devolver el pago {notification.Reference}.");
            }
        }

        await UnitOfWork.CommitAsync(cancellationToken);
    }
}
