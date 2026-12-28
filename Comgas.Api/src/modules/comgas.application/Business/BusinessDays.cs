using System.ComponentModel.DataAnnotations;
using Comgas.BuildingBlocks.Domain.Time;

namespace Comgas.Application.Business;

/// <summary>Los filtros por fechas: días de Cuba, con el primero y el último incluidos. Sin una de las dos, no hay límite por ese lado.</summary>
public static class BusinessDays
{
    private static readonly DateOnly First = new(2020, 1, 1);
    private static readonly DateOnly Last = new(2099, 12, 31);

    /// <summary>El inicio, antes o el mismo día que el fin; los dos, entre 2020 y 2099.</summary>
    public static IEnumerable<ValidationResult> Validate(DateOnly? from, DateOnly? to)
    {
        var (first, last) = (from ?? First, to ?? Last);
        if (first < First || last > Last || first > last)
        {
            yield return new ValidationResult("The dates must be between 2020 and 2099, and the first one cannot be after the last one.", ["From", "To"]);
        }
    }

    /// <summary>Desde qué hora (UTC, incluida) y hasta cuál (sin incluir).</summary>
    public static (DateTime Since, DateTime Until) Range(this IDateTimeProvider clock, DateOnly? from, DateOnly? to)
    {
        ArgumentNullException.ThrowIfNull(clock);
        return (clock.StartOfBusinessDay(from ?? First), clock.StartOfBusinessDay((to ?? Last).AddDays(1)));
    }
}
