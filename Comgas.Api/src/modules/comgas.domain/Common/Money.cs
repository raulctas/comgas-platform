using System.Globalization;
using Comgas.BuildingBlocks.Domain.ValueObjects;

namespace Comgas.Domain.Common;

/// <summary>Importe con su divisa (DIN-05). Se redondea a céntimos.</summary>
public sealed class Money : ValueObject
{
    public const string Usd = "USD";

    public Money(decimal amount, string currencyId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(currencyId);
        if (currencyId.Length != 3)
        {
            throw new ArgumentException($"'{currencyId}' is not an ISO 4217 currency code.", nameof(currencyId));
        }

        Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        CurrencyId = currencyId.ToUpperInvariant();
    }

    public decimal Amount { get; private set; }

    public string CurrencyId { get; private set; }

    public static Money Dollars(decimal amount) => new(amount, Usd);

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Amount:0.00} {CurrencyId}");

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Amount;
        yield return CurrencyId;
    }
}
