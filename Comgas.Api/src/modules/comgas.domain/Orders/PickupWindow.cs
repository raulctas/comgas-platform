using Comgas.Domain.PickupPoints;

namespace Comgas.Domain.Orders;

/// <summary>Lo más tarde que puede estar listo un pedido: 72 horas después de pagarlo, con el punto abierto. En cuanto está listo se puede recoger.</summary>
public static class PickupWindow
{
    public static readonly TimeSpan PreparationTime = TimeSpan.FromHours(72);

    /// <summary>
    /// Cuánto falta desde esa hora (la del punto) hasta que esté abierto: cero si ya lo está, y también si el punto no
    /// tiene horario.
    /// </summary>
    public static TimeSpan UntilOpen(DateTime local, IReadOnlyCollection<OpeningHours> openingHours)
    {
        ArgumentNullException.ThrowIfNull(openingHours);
        // Ocho días: el último es el mismo día de la semana, por si hoy ya ha cerrado y solo abre ese día.
        var next = Enumerable.Range(0, 8)
            .Select(days => local.Date.AddDays(days))
            .SelectMany(date => openingHours
                .Where(hours => (int)hours.WeekDay % 7 == (int)date.DayOfWeek)
                .Select(hours => (Opens: date + hours.OpensAt.ToTimeSpan(), Closes: date + hours.ClosesAt.ToTimeSpan())))
            .Where(day => day.Closes > local)
            .Select(day => day.Opens)
            .DefaultIfEmpty(local)
            .Min();
        return next > local ? next - local : TimeSpan.Zero;
    }
}
