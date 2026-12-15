using Comgas.Application.Business.Orders;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;
using Microsoft.Extensions.Options;

namespace Comgas.Application.Business.Payments.Commands;

/// <summary>POST ~/orders/{reservationCode}/payments: con el token de acceso del pedido (o la cuenta que lo hizo).</summary>
public sealed record StartOrderPaymentCommand(string ReservationCode, string? AccessToken) : Command<PaymentRedirectDto>;

/// <summary>Sección Payments: adónde vuelve el navegador tras pagar.</summary>
public sealed class PaymentOptions
{
    public const string SectionName = "Payments";

    /// <summary>Página de seguimiento del pedido en la web, con {reservationCode} y {accessToken}.</summary>
    public string ReturnUrl { get; set; } = "http://localhost:5173/orders/{reservationCode}?t={accessToken}";
}

/// <summary>Crea el pago pendiente por el total del pedido y devuelve los datos para ir a la pasarela.</summary>
public sealed class StartOrderPaymentCommandHandler(
    IUnitOfWork unitOfWork,
    IOrderRepository orders,
    IPaymentRepository payments,
    IPaymentGateway gateway,
    IUserContextProvider users,
    IOptions<PaymentOptions> options) : CommandHandler<StartOrderPaymentCommand, PaymentRedirectDto>(unitOfWork)
{
    public override async Task<PaymentRedirectDto> Handle(StartOrderPaymentCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var order = await OrderAccess.Find(orders, users, command.ReservationCode, command.AccessToken, cancellationToken);
        if (order.Status != OrderStatus.Placed)
        {
            throw new ConflictException(ComgasErrors.OrderInvalidStatusTransition, "Only placed orders can be paid.");
        }

        var payment = Payment.Start(order.Id, order.Total, gateway.Provider);
        payments.Insert(payment);
        await UnitOfWork.CommitAsync(cancellationToken);
        var returnUrl = options.Value.ReturnUrl
            .Replace("{reservationCode}", order.ReservationCode.Value, StringComparison.Ordinal)
            .Replace("{accessToken}", Uri.EscapeDataString(command.AccessToken ?? string.Empty), StringComparison.Ordinal);
        return await gateway.Start(new PaymentStartRequest(payment.Id, order.ReservationCode.Value, order.Total, order.LanguageCode, returnUrl), cancellationToken);
    }
}
