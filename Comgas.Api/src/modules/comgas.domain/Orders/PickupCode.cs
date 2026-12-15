using Comgas.BuildingBlocks.Domain.ValueObjects;

namespace Comgas.Domain.Orders;

/// <summary>
/// Código de recogida: el contenido del QR (CG1.{códigoDeReserva}.{token de 16 bytes en Base64Url}) y un código de
/// verificación de 6 caracteres que se imprime debajo, por si el QR no se lee. Se guarda cifrado.
/// </summary>
public sealed class PickupCode : ValueObject
{
    public const string Prefix = "CG1";
    public const int VerificationCodeLength = 6;

    public PickupCode(string content, string verificationCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(verificationCode);
        Content = content;
        VerificationCode = verificationCode;
    }

    public string Content { get; }

    public string VerificationCode { get; }

    public static PickupCode Generate(ReservationCode reservationCode)
    {
        ArgumentNullException.ThrowIfNull(reservationCode);
        var token = OrderAccessToken.Base64Url(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16));
        return new PickupCode($"{Prefix}.{reservationCode.Value}.{token}", ReservationCode.RandomString(VerificationCodeLength));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Content;
        yield return VerificationCode;
    }
}

/// <summary>
/// Desde cuándo se puede recoger: pago + 24 h, llevado a la siguiente apertura del punto si está cerrado; el seguimiento,
/// 72 h después de esa fecha. En hora de Cuba; horas naturales mientras el cliente no diga otra cosa.
/// </summary>
public static class PickupWindowCalculator
{
    public static readonly TimeSpan PreparationTime = TimeSpan.FromHours(24);
    public static readonly TimeSpan FollowUpAfter = TimeSpan.FromHours(72);

    public static (DateTime AvailableFrom, DateTime FollowUpAt) Calculate(DateTime paidAtUtc, IReadOnlyCollection<PickupPoints.PickupPointOpeningHour> openingHours, TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(openingHours);
        ArgumentNullException.ThrowIfNull(timeZone);
        var earliestUtc = DateTime.SpecifyKind(paidAtUtc, DateTimeKind.Utc) + PreparationTime;
        var local = TimeZoneInfo.ConvertTimeFromUtc(earliestUtc, timeZone);
        var availableLocal = NextOpening(local, openingHours) ?? local;
        var availableUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(availableLocal, DateTimeKind.Unspecified), timeZone);
        return (availableUtc, availableUtc + FollowUpAfter);
    }

    private static DateTime? NextOpening(DateTime local, IReadOnlyCollection<PickupPoints.PickupPointOpeningHour> openingHours)
    {
        for (var day = 0; day < 8; day++)
        {
            var date = local.Date.AddDays(day);
            var weekDay = ToWeekDay(date.DayOfWeek);
            foreach (var hours in openingHours.Where(hours => hours.WeekDay == weekDay).OrderBy(hours => hours.OpensAt))
            {
                var opens = date + hours.OpensAt.ToTimeSpan();
                var closes = date + hours.ClosesAt.ToTimeSpan();
                if (local < closes)
                {
                    return local > opens ? local : opens;
                }
            }
        }

        return null;
    }

    private static PickupPoints.WeekDay ToWeekDay(DayOfWeek day) => day == DayOfWeek.Sunday ? PickupPoints.WeekDay.Sunday : (PickupPoints.WeekDay)(int)day;
}
