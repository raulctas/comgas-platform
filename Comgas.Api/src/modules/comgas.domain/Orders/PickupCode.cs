using System.Security.Cryptography;
using System.Text;
using Comgas.BuildingBlocks.Domain.ValueObjects;

namespace Comgas.Domain.Orders;

/// <summary>
/// Código de recogida, que se da al pagar: el contenido del QR (CG1.{código de reserva}.{16 bytes al azar en Base64Url}) y
/// un código corto para teclearlo si el QR no se lee. Quien lo tiene puede llevarse el pedido, así que se guarda cifrado.
/// </summary>
public sealed class PickupCode : ValueObject
{
    public const int VerificationCodeLength = 6;

    private const string Prefix = "CG1";

    private PickupCode(string content, string verificationCode)
    {
        Content = content;
        VerificationCode = verificationCode;
    }

    /// <summary>Lo que lleva el QR.</summary>
    public string Content { get; }

    public string VerificationCode { get; }

    public static PickupCode Generate(ReservationCode reservationCode)
    {
        ArgumentNullException.ThrowIfNull(reservationCode);
        return new PickupCode(
            $"{Prefix}.{reservationCode.Value}.{OrderAccessToken.Base64Url(RandomNumberGenerator.GetBytes(16))}",
            ReservationCode.RandomString(VerificationCodeLength));
    }

    /// <summary>De qué pedido es el QR leído, o null si no es un código de recogida.</summary>
    public static string? ReadReservationCode(string? content) =>
        content?.Trim().Split('.') is [Prefix, var reservationCode, _] ? reservationCode : null;

    /// <summary>Si lo leído del QR, o el código corto tecleado, es de este pedido.</summary>
    public bool Matches(string? content, string? verificationCode) =>
        string.IsNullOrWhiteSpace(content)
            ? AreEqual(verificationCode?.Trim().ToUpperInvariant(), VerificationCode)
            : AreEqual(content.Trim(), Content);

    private static bool AreEqual(string? presented, string expected) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(presented ?? string.Empty), Encoding.UTF8.GetBytes(expected));

    /// <summary>Lo contrario de <see cref="ToString"/>, para leer el que está guardado.</summary>
    public static PickupCode Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var separator = text.LastIndexOf('.');
        return separator > 0
            ? new PickupCode(text[..separator], text[(separator + 1)..])
            : throw new FormatException("It is not a pickup code.");
    }

    public override string ToString() => $"{Content}.{VerificationCode}";

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Content;
        yield return VerificationCode;
    }
}
