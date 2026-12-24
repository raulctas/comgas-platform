using System.Text.Json;
using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Emails;
using Comgas.Application.Business.Security;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain.Emails;
using Comgas.Domain.Orders;

namespace Comgas.Application.Business.Orders;

/// <summary>Dibuja un texto como código QR.</summary>
public interface IQrCodeRenderer
{
    string Svg(string content);

    byte[] Png(string content);
}

/// <summary>Da y lee los códigos de recogida, que se guardan cifrados en el pedido.</summary>
public sealed class PickupCodes(ISecretProtector protector)
{
    public string Issue(ReservationCode reservationCode) => protector.Protect(PickupCode.Generate(reservationCode).ToString());

    /// <summary>El código del pedido, o null si ahora no tiene (sin pagar, entregado, cancelado).</summary>
    public PickupCode? Find(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        return order.HasPickupCode ? PickupCode.Parse(protector.Unprotect(order.ProtectedPickupCode!)) : null;
    }
}

public sealed record PickupCodeDto(string QrSvg, string VerificationCode, DateTime PickupAvailableFrom, PickupPointDto PickupPoint);

/// <summary>GET ~/orders/{código}/pickup-code: para quien lo compró. 404 si el pedido no tiene código ahora.</summary>
public sealed record GetOrderPickupCodeQuery(string ReservationCode, string? AccessToken) : Query<PickupCodeDto>;

public sealed class GetOrderPickupCodeQueryHandler(OrderAccess access, PickupCodes codes, IQrCodeRenderer qr, ICatalogReadRepository catalog)
    : QueryHandler<GetOrderPickupCodeQuery, PickupCodeDto>
{
    public override async Task<PickupCodeDto> Handle(GetOrderPickupCodeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var order = await access.Find(query.ReservationCode, query.AccessToken, cancellationToken);
        var code = codes.Find(order) ?? throw new NotFoundException(nameof(PickupCode), query.ReservationCode);
        var point = await catalog.FindPickupPoint(order.PickupPointId, cancellationToken)
            ?? throw new NotFoundException("PickupPoint", order.PickupPointId);
        return new PickupCodeDto(qr.Svg(code.Content), code.VerificationCode, order.PickupAvailableFrom!.Value, point);
    }
}

/// <summary>El QR incrustado en los correos. Se dibuja al enviarlos, así el contenido no pasa por la cola.</summary>
public sealed class PickupCodeAttachmentProvider(IOrderRepository orders, PickupCodes codes, IQrCodeRenderer qr) : IEmailAttachmentProvider
{
    public const string AttachmentKind = "pickup-code";

    public string Kind => AttachmentKind;

    public async Task<IReadOnlyList<EmailAttachment>> GetAttachments(OutboxEmail email, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(email);
        using var data = JsonDocument.Parse(email.TemplateData);
        var reservationCode = ReservationCode.Parse(data.RootElement.GetProperty("reservationCode").GetString()!);
        var order = await orders.FindByReservationCode(reservationCode, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), reservationCode.Value);
        // Si se entrega antes de que salga el correo, el código ya no sirve: va sin él.
        return codes.Find(order) is { } code
            ? [new EmailAttachment("qr.png", "image/png", qr.Png(code.Content), "qr")]
            : [];
    }
}
