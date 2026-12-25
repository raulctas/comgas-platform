using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
using Comgas.BuildingBlocks.Domain.ValueObjects;

namespace Comgas.Domain.Contracts;

/// <summary>
/// Número de contrato: prefijo, año, correlativo de 6 dígitos y dígito de control Luhn sobre año y correlativo
/// (CG-2027-000123-7). El dígito detecta casi todos los errores al teclearlo; el número no es secreto.
/// </summary>
public sealed partial class ContractNumber : ValueObject
{
    public const string Prefix = "CG";
    public const int Length = 16;

    private ContractNumber(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static ContractNumber Create(int year, int sequence)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(year, 2000);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(year, 9999);
        ArgumentOutOfRangeException.ThrowIfLessThan(sequence, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(sequence, 999_999);
        var digits = string.Create(CultureInfo.InvariantCulture, $"{year:D4}{sequence:D6}");
        return new ContractNumber(string.Create(CultureInfo.InvariantCulture, $"{Prefix}-{year:D4}-{sequence:D6}-{CheckDigit(digits)}"));
    }

    /// <summary>Un número ya guardado; lanza FormatException si no es válido.</summary>
    public static ContractNumber Parse(string text) =>
        TryParse(text, out var number) ? number : throw new FormatException($"'{text}' is not a valid contract number.");

    /// <summary>Acepta minúsculas y espacios alrededor; falla si el formato o el dígito de control no cuadran.</summary>
    public static bool TryParse(string? text, [NotNullWhen(true)] out ContractNumber? number)
    {
        number = null;
        var candidate = text?.Trim().ToUpperInvariant();
        var match = candidate is null ? Match.Empty : Format().Match(candidate);
        if (!match.Success || CheckDigit(match.Groups["year"].Value + match.Groups["sequence"].Value) != match.Groups["check"].Value[0] - '0')
        {
            return false;
        }

        number = new ContractNumber(candidate!);
        return true;
    }

    public override string ToString() => Value;

    /// <summary>Luhn: desde la derecha, se duplica uno de cada dos dígitos.</summary>
    internal static int CheckDigit(string digits)
    {
        var sum = 0;
        for (var position = 0; position < digits.Length; position++)
        {
            var digit = digits[digits.Length - 1 - position] - '0';
            if (position % 2 == 0)
            {
                digit *= 2;
                digit = digit > 9 ? digit - 9 : digit;
            }

            sum += digit;
        }

        return (10 - (sum % 10)) % 10;
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    [GeneratedRegex(@"^CG-(?<year>\d{4})-(?<sequence>\d{6})-(?<check>\d)$")]
    private static partial Regex Format();
}

/// <summary>Carné de identidad cubano: exactamente 11 dígitos.</summary>
public sealed partial class NationalId : ValueObject
{
    public NationalId(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (!Format().IsMatch(value))
        {
            throw new ArgumentException("A national id has exactly 11 digits.", nameof(value));
        }

        Value = value;
    }

    public string Value { get; }

    /// <summary>Solo los 4 últimos dígitos, para correos y pantallas (*******1234).</summary>
    public string Masked => string.Concat(new string('*', 7), Value[7..]);

    public override string ToString() => Value;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    [GeneratedRegex(@"^\d{11}$")]
    private static partial Regex Format();
}

/// <summary>Teléfono en formato internacional E.164 (+5355555555). Se aceptan espacios y guiones al escribirlo.</summary>
public sealed partial class PhoneNumber : ValueObject
{
    public PhoneNumber(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var compact = Separators().Replace(value, string.Empty);
        if (!Format().IsMatch(compact))
        {
            throw new ArgumentException("A phone number follows E.164 (+ and 7 to 15 digits).", nameof(value));
        }

        Value = compact;
    }

    public string Value { get; }

    /// <summary>Null si está vacío o no lleva el prefijo del país.</summary>
    public static PhoneNumber? TryCreate(string? value) =>
        Format().IsMatch(Separators().Replace(value ?? string.Empty, string.Empty)) ? new PhoneNumber(value!) : null;

    public override string ToString() => Value;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    [GeneratedRegex(@"^\+[1-9]\d{6,14}$")]
    private static partial Regex Format();

    [GeneratedRegex(@"[\s\-()]")]
    private static partial Regex Separators();
}
