namespace Comgas.BuildingBlocks.Domain.Time;

/// <summary>La hora del sistema, para que el dominio y los tests no dependan del reloj.</summary>
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }

    /// <summary>La fecha de hoy en la zona horaria del negocio (Cuba).</summary>
    DateOnly Today { get; }

    /// <summary>La zona horaria del negocio (America/Havana), para horarios de los puntos y plazos.</summary>
    TimeZoneInfo BusinessTimeZone { get; }
}
