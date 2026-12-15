using System.Text.Json;
using Comgas.Application.Business.Emails;
using Comgas.Application.Business.Payments;
using Comgas.Domain.Emails;
using Comgas.Domain.Orders;
using Comgas.Infrastructure.Emails;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using QRCoder;

namespace Comgas.Infrastructure.Payments;

/// <summary>Data Protection con un propósito propio; las claves se comparten entre la API y el worker (DataProtection:KeysPath).</summary>
public sealed class DataProtectionSecretProtector(IDataProtectionProvider provider) : ISecretProtector
{
    private readonly IDataProtector _protector = provider.CreateProtector("Comgas.Secrets.v1");

    public string Protect(string secret) => _protector.Protect(secret);

    public string Unprotect(string protectedSecret) => _protector.Unprotect(protectedSecret);
}

/// <summary>Enlace de seguimiento a partir de la dirección de la web (Emails:WebUrl) y el token cifrado del pedido.</summary>
public sealed class OrderLinks(IOptions<EmailOptions> options, ISecretProtector protector) : IOrderLinks
{
    public string TrackingUrl(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        var url = $"{options.Value.WebUrl.TrimEnd('/')}/orders/{order.ReservationCode.Value}";
        return order.AccessTokenProtected is null ? url : $"{url}?t={Uri.EscapeDataString(protector.Unprotect(order.AccessTokenProtected))}";
    }
}

/// <summary>El QR de recogida como PNG incrustado (cid:qr) en order.paid, order.ready_for_pickup, order.not_collected y commercial.order_paid.</summary>
public sealed class PickupQrAttachmentProvider(IOrderRepository orders, ISecretProtector protector) : IEmailAttachmentProvider
{
    public string Kind => Application.Business.Payments.Events.PaidOrderEmailData.PickupQrAttachment;

    public async Task<IReadOnlyList<EmailAttachment>> GetAttachments(OutboxEmail email, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(email);
        using var data = JsonDocument.Parse(email.TemplateData);
        var code = ReservationCode.Parse(data.RootElement.GetProperty("reservationCode").GetString()!);
        var order = await orders.FindByReservationCode(code, cancellationToken)
            ?? throw new InvalidOperationException($"Order {code} not found.");
        var content = protector.Unprotect(order.PickupCodeProtected ?? throw new InvalidOperationException($"Order {code} has no pickup code."));
        using var generator = new QRCodeGenerator();
        using var qr = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.M);
        var png = new PngByteQRCode(qr).GetGraphic(8);
        return [new EmailAttachment("qr.png", "image/png", png, "qr")];
    }
}

/// <summary>QR en SVG para la página de seguimiento.</summary>
public sealed class QrCodeRenderer : Application.Business.Orders.Queries.IQrCodeRenderer
{
    public string Svg(string content)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.M);
        return new SvgQRCode(data).GetGraphic(8);
    }
}
