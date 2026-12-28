using System.ComponentModel.DataAnnotations;
using Comgas.BuildingBlocks.Domain.Time;
using Microsoft.Extensions.Options;

namespace Comgas.BuildingBlocks.Infrastructure.Time;

/// <summary>Zona horaria del negocio: la de los puntos de entrega.</summary>
public sealed class BusinessTimeOptions
{
    public const string SectionName = "BusinessTime";

    [Required]
    public string TimeZoneId { get; set; } = "America/Havana";
}

/// <summary>El reloj del sistema. Today es la fecha en la zona del negocio, no en UTC.</summary>
public sealed class SystemDateTimeProvider(IOptions<BusinessTimeOptions> options, TimeProvider timeProvider) : IDateTimeProvider
{
    private readonly TimeZoneInfo _businessTimeZone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZoneId);

    public DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public DateOnly Today => DateOnly.FromDateTime(ToBusinessTime(UtcNow));

    public DateTime ToBusinessTime(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc, _businessTimeZone);

    public DateTime StartOfBusinessDay(DateOnly day)
    {
        // En Cuba la hora cambia a medianoche: un día puede empezar a la 1:00, o tener dos veces las 0:00.
        var midnight = day.ToDateTime(TimeOnly.MinValue);
        var start = _businessTimeZone.IsInvalidTime(midnight) ? midnight.AddHours(1) : midnight;
        var offset = _businessTimeZone.IsAmbiguousTime(start) ? _businessTimeZone.GetAmbiguousTimeOffsets(start).Max() : _businessTimeZone.GetUtcOffset(start);
        return DateTime.SpecifyKind(start - offset, DateTimeKind.Utc);
    }
}
