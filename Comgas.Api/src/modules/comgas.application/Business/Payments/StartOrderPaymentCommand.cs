using Comgas.Application.Business.Orders;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;

namespace Comgas.Application.Business.Payments;

/// <summary>POST ~/orders/{código}/payments: con la sesión de quien lo compró o el token de acceso del pedido.</summary>
public sealed record StartOrderPaymentCommand(string ReservationCode, string? AccessToken) : Command<PaymentRedirectDto>;

/// <summary>
/// Crea un pago pendiente por el total del pedido y dice adónde ir a pagar. Cada intento es un pago nuevo. 409
/// PaymentNotAvailable si no puede pagar aquí y OrderInvalidStatusTransition si el pedido ya no espera el pago.
/// </summary>
public sealed class StartOrderPaymentCommandHandler(IUnitOfWork unitOfWork, OrderAccess access, IPaymentRepository payments, IPaymentGateway gateway, PaymentAvailability availability)
    : CommandHandler<StartOrderPaymentCommand, PaymentRedirectDto>(unitOfWork)
{
    public override async Task<PaymentRedirectDto> Handle(StartOrderPaymentCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var order = await access.Find(command.ReservationCode, command.AccessToken, cancellationToken);
        if (!await availability.IsAvailableFor(order, cancellationToken))
        {
            throw new ConflictException(ComgasErrors.PaymentNotAvailable, "There is no payment gateway.");
        }

        if (order.Status != OrderStatus.Placed)
        {
            throw new ConflictException(ComgasErrors.OrderInvalidStatusTransition, "Only placed orders can be paid.");
        }

        var payment = Payment.Start(order.Id, order.Total, gateway.Provider);
        payments.Insert(payment);
        await UnitOfWork.CommitAsync(cancellationToken);
        return await gateway.Start(payment, order.ReservationCode.Value, cancellationToken);
    }
}
