using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Comgas.Application.Business.Accounts;
using Comgas.Infrastructure.Emails;
using Microsoft.Extensions.Options;

namespace Comgas.Infrastructure.Accounts;

/// <summary>PBKDF2-SHA256, 600.000 iteraciones, sal de 16 bytes: "pbkdf2-sha256$iteraciones$sal$hash".</summary>
public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int Iterations = 600_000;
    private const string Prefix = "pbkdf2-sha256";

    public string Hash(string password)
    {
        ArgumentNullException.ThrowIfNull(password);
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return string.Create(CultureInfo.InvariantCulture, $"{Prefix}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}");
    }

    public bool Verify(string passwordHash, string password)
    {
        ArgumentNullException.ThrowIfNull(passwordHash);
        ArgumentNullException.ThrowIfNull(password);
        var parts = passwordHash.Split('$');
        if (parts.Length != 4 || parts[0] != Prefix || !int.TryParse(parts[1], CultureInfo.InvariantCulture, out var iterations))
        {
            return false;
        }

        var expected = Convert.FromBase64String(parts[3]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromBase64String(parts[2]), iterations, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }
}

/// <summary>TOTP (RFC 6238): HMAC-SHA1, pasos de 30 s, 6 dígitos y ±1 paso de margen. Clave de 20 bytes en Base32.</summary>
public sealed class TotpAuthenticator(IOptions<EmailOptions> options) : ITwoFactorAuthenticator
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public string GenerateSecret() => ToBase32(RandomNumberGenerator.GetBytes(20));

    public string ProvisioningUri(string secret, string email)
    {
        var issuer = Uri.EscapeDataString(options.Value.FromName is { Length: > 0 } name ? name : "Energy Comgas");
        return $"otpauth://totp/{issuer}:{Uri.EscapeDataString(email)}?secret={secret}&issuer={issuer}&digits=6&period=30";
    }

    public long? Verify(string secret, string code, DateTime now)
    {
        if (code is not { Length: 6 } || !code.All(char.IsAsciiDigit))
        {
            return null;
        }

        var key = FromBase32(secret);
        var step = new DateTimeOffset(now, TimeSpan.Zero).ToUnixTimeSeconds() / 30;
        for (var offset = -1; offset <= 1; offset++)
        {
            if (CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Code(key, step + offset)), Encoding.ASCII.GetBytes(code)))
            {
                return step + offset;
            }
        }

        return null;
    }

    [SuppressMessage("Security", "CA5350:Do Not Use Weak Cryptographic Algorithms", Justification = "TOTP (RFC 6238) usa HMAC-SHA1, el único que admiten las apps de autenticación; HMAC-SHA1 no tiene los problemas de SHA-1 a secas.")]
    internal static string Code(byte[] key, long step)
    {
        var counter = new byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, step);
        var hash = HMACSHA1.HashData(key, counter);
        var offset = hash[^1] & 0x0F;
        var value = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        return (value % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }

    internal static string ToBase32(byte[] data)
    {
        var builder = new StringBuilder();
        int buffer = 0, bits = 0;
        foreach (var value in data)
        {
            buffer = (buffer << 8) | value;
            bits += 8;
            while (bits >= 5)
            {
                builder.Append(Alphabet[(buffer >> (bits - 5)) & 31]);
                bits -= 5;
            }
        }

        if (bits > 0)
        {
            builder.Append(Alphabet[(buffer << (5 - bits)) & 31]);
        }

        return builder.ToString();
    }

    internal static byte[] FromBase32(string text)
    {
        var bytes = new List<byte>();
        int buffer = 0, bits = 0;
        foreach (var character in text.TrimEnd('=').ToUpperInvariant())
        {
            buffer = (buffer << 5) | Alphabet.IndexOf(character, StringComparison.Ordinal);
            bits += 5;
            if (bits >= 8)
            {
                bytes.Add((byte)((buffer >> (bits - 8)) & 0xFF));
                bits -= 8;
            }
        }

        return [.. bytes];
    }
}

/// <summary>/reset-password?email=…&amp;token=… (con &amp;invite=1 en la invitación de gestores).</summary>
public sealed class AccountLinks(IOptions<EmailOptions> options) : IAccountLinks
{
    public string PasswordUrl(string email, string token, bool isInvitation) =>
        $"{options.Value.WebUrl.TrimEnd('/')}/reset-password?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}{(isInvitation ? "&invite=1" : string.Empty)}";

    public string EmailConfirmationUrl(Guid userId, string token) =>
        $"{options.Value.WebUrl.TrimEnd('/')}/confirm-email?userId={userId}&token={Uri.EscapeDataString(token)}";
}
