namespace Comgas.BuildingBlocks.Domain.Time;

/// <summary>La hora del sistema, para que el dominio y los tests no dependan del reloj.</summary>
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }

    /// <summary>La fecha de hoy en la zona horaria del negocio (Cuba).</summary>
    DateOnly Today { get; }

    /// <summary>Una hora UTC en la zona horaria del negocio, para enseñársela a alguien.</summary>
    DateTime ToBusinessTime(DateTime utc);

    /// <summary>La hora UTC a la que empieza un día en la zona horaria del negocio.</summary>
    DateTime StartOfBusinessDay(DateOnly day);
}
