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
}
