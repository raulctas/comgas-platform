using Comgas.Application.Business.Orders;
using QRCoder;

namespace Comgas.Infrastructure.Orders;

/// <summary>Códigos QR con QRCoder, con corrección de errores media: se leen en una pantalla rayada o en un papel arrugado.</summary>
public sealed class QrCodeRenderer : IQrCodeRenderer
{
    public string Svg(string content)
    {
        using var data = QRCodeGenerator.GenerateQrCode(content, QRCodeGenerator.ECCLevel.M);
        using var svg = new SvgQRCode(data);
        return svg.GetGraphic(8);
    }

    public byte[] Png(string content)
    {
        using var data = QRCodeGenerator.GenerateQrCode(content, QRCodeGenerator.ECCLevel.M);
        using var png = new PngByteQRCode(data);
        return png.GetGraphic(8);
    }
}
