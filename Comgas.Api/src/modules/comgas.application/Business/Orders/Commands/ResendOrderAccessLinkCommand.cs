using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Comgas.Application.Business.Payments;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain.Emails;
using Comgas.Domain.Orders;

namespace Comgas.Application.Business.Orders.Commands;

/// <summary>POST ~/orders/access-links: con el código y el correo del pagador, un enlace nuevo por correo.</summary>
public sealed record ResendOrderAccessLinkCommand : Command
{
    [Required]
    public string ReservationCode { get; init; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; init; } = string.Empty;
}

/// <summary>
/// Si el código y el correo del pagador cuadran, cambia el token (el enlace anterior deja de valer) y deja en cola
/// order.access_link. Responde igual cuadren o no, para no revelar qué pedidos existen.
/// </summary>
public sealed class ResendOrderAccessLinkCommandHandler(
    IUnitOfWork unitOfWork,
    IOrderRepository orders,
    IOutboxEmailRepository outboxEmails,
    ISecretProtector protector,
    IOrderLinks links) : CommandHandler<ResendOrderAccessLinkCommand>(unitOfWork)
{
    public override async Task Handle(ResendOrderAccessLinkCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var order = Domain.Orders.ReservationCode.TryParse(command.ReservationCode, out var code)
            ? await orders.FindByReservationCode(code, cancellationToken)
            : null;
        if (order is null || !string.Equals(order.Payer.Email, command.Email.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var token = order.RotateAccessToken();
        order.KeepProtectedAccessToken(protector.Protect(token.Value));
        var data = new Dictionary<string, string>
        {
            ["payerName"] = order.Payer.FullName,
            ["reservationCode"] = order.ReservationCode.Value,
            ["orderUrl"] = links.TrackingUrl(order),
        };
        outboxEmails.Insert(OutboxEmail.Queue(order.Payer.Email, EmailTemplateCode.OrderAccessLink, order.LanguageCode, JsonSerializer.Serialize(data)));
        await UnitOfWork.CommitAsync(cancellationToken);
    }
}
