using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Comgas.BuildingBlocks.Domain.ValueObjects;
using Comgas.Domain.Contacts;
using Comgas.Domain.Contracts;

namespace Comgas.Domain.Orders;

/// <summary>Código de reserva: 10 caracteres de un alfabeto sin símbolos confundibles (sin 0/O ni 1/I).</summary>
public sealed partial class ReservationCode : ValueObject
{
    public const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    public const int Length = 10;

    private ReservationCode(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static ReservationCode Generate() => new(RandomString(Length));

    public static bool TryParse(string? text, [NotNullWhen(true)] out ReservationCode? code)
    {
        var candidate = text?.Trim().ToUpperInvariant();
        code = candidate is not null && Format().IsMatch(candidate) ? new ReservationCode(candidate) : null;
        return code is not null;
    }

    public static ReservationCode Parse(string text) =>
        TryParse(text, out var code) ? code : throw new FormatException($"'{text}' is not a reservation code.");

    /// <summary>Caracteres al azar del alfabeto (también para el código de verificación del QR).</summary>
    public static string RandomString(int length) =>
        string.Create(length, 0, (chars, _) =>
        {
            for (var index = 0; index < chars.Length; index++)
            {
                chars[index] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
            }
        });

    public override string ToString() => Value;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    [GeneratedRegex("^[A-HJ-NP-Z2-9]{10}$")]
    private static partial Regex Format();
}

/// <summary>
/// Token de acceso del pedido: 32 bytes aleatorios en Base64Url. Se entrega una sola vez, al crear el pedido, y solo se
/// guarda su hash SHA-256: quien tenga el enlace de seguimiento puede ver y pagar el pedido.
/// </summary>
public sealed class OrderAccessToken
{
    private OrderAccessToken(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public string Hash => HashOf(Value);

    public static OrderAccessToken Generate() => new(Base64Url(RandomNumberGenerator.GetBytes(32)));

    public static string HashOf(string token)
    {
        ArgumentNullException.ThrowIfNull(token);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }

    /// <summary>Compara en tiempo constante el token recibido con el hash guardado.</summary>
    public static bool Matches(string? token, string storedHash)
    {
        ArgumentNullException.ThrowIfNull(storedHash);
        return token is not null && CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(HashOf(token)), Encoding.ASCII.GetBytes(storedHash));
    }

    internal static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

/// <summary>Datos del cliente copiados del contrato al comprar: el pedido no cambia si el contrato se edita después.</summary>
public sealed class HolderSnapshot : ValueObject
{
    public HolderSnapshot(string fullName, string? nationalId, string? phone, string email, Guid? municipalityId)
    {
        FullName = fullName;
        NationalId = nationalId;
        Phone = phone;
        Email = email;
        MunicipalityId = municipalityId;
    }

    public string FullName { get; private set; }

    public string? NationalId { get; private set; }

    public string? Phone { get; private set; }

    public string Email { get; private set; }

    public Guid? MunicipalityId { get; private set; }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return FullName;
        yield return NationalId;
        yield return Phone;
        yield return Email;
        yield return MunicipalityId;
    }
}

/// <summary>
/// Quién recoge el pedido en Cuba, con sus datos copiados al comprar: es a quien se le pide el carné y a quien se llama.
/// ContactId es el contacto del que salieron, para repetir el pedido; null en los de ejemplo.
/// </summary>
public sealed class PickupPerson : ValueObject
{
    public PickupPerson(Guid? contactId, string fullName, string nationalId, string phone)
    {
        ContactId = contactId;
        FullName = fullName;
        NationalId = nationalId;
        Phone = phone;
    }

    public Guid? ContactId { get; private set; }

    public string FullName { get; private set; }

    public string NationalId { get; private set; }

    public string Phone { get; private set; }

    public static PickupPerson From(Contact contact)
    {
        ArgumentNullException.ThrowIfNull(contact);
        return new PickupPerson(contact.Id, contact.FullName, contact.NationalId.Value, contact.Phone.Value);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return ContactId;
        yield return FullName;
        yield return NationalId;
        yield return Phone;
    }
}

/// <summary>Quien paga: puede ser el cliente o cualquier otra persona, en Cuba o fuera.</summary>
public sealed class PayerDetails : ValueObject
{
    public const int FullNameMaxLength = 120;
    public const int EmailMaxLength = 254;

    public PayerDetails(string fullName, string email, string? phone, string countryId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(countryId);
        FullName = fullName.Trim();
        Email = email.Trim();
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        CountryId = countryId.Trim().ToUpperInvariant();
    }

    public string FullName { get; private set; }

    public string Email { get; private set; }

    public string? Phone { get; private set; }

    /// <summary>ISO 3166-1 alfa-2.</summary>
    public string CountryId { get; private set; }

    /// <summary>a***@example.com</summary>
    public string EmailMasked
    {
        get
        {
            var at = Email.IndexOf('@', StringComparison.Ordinal);
            return at <= 1 ? Email : string.Concat(Email.AsSpan(0, 1), "***", Email.AsSpan(at));
        }
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return FullName;
        yield return Email;
        yield return Phone;
        yield return CountryId;
    }
}

/// <summary>Quien se llevó el pedido, con el carné que enseñó en el punto.</summary>
public sealed record OrderCollector(string FullName, NationalId NationalId);
