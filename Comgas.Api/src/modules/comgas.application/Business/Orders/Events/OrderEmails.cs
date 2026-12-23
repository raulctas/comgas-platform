using System.Globalization;
using System.Text.Json;
using Comgas.Application.Business.Catalog;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Emails;
using Comgas.Domain.Orders;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Users;

namespace Comgas.Application.Business.Orders.Events;

/// <summary>
/// Deja en cola un correo sobre un pedido para quien paga y para el titular (uno solo si comparten dirección), cada uno
/// con su nombre. El botón para ver el pedido solo lo lleva quien lo compró con su cuenta: los demás no podrían abrirlo.
/// </summary>
public sealed class OrderEmails(ICatalogReadRepository catalog, IUserRepository users, IOutboxEmailRepository outboxEmails, IDateTimeProvider clock)
{
    public async Task Queue(Order order, string templateCode, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(order);
        var data = await Data(order, cancellationToken);
        var accountEmail = order.CustomerUserId is { } userId
            ? (await users.FindById(userId, cancellationToken))?.Email
            : null;
        (string Name, string Email)[] recipients = [(order.Payer.FullName, order.Payer.Email), (order.Holder.FullName, order.Holder.Email)];
        foreach (var (name, email) in recipients.DistinctBy(recipient => recipient.Email, StringComparer.OrdinalIgnoreCase))
        {
            data["recipientName"] = name;
            data["hasAccount"] = string.Equals(email, accountEmail, StringComparison.OrdinalIgnoreCase) ? "1" : string.Empty;
            outboxEmails.Insert(OutboxEmail.Queue(email, templateCode, order.LanguageCode, JsonSerializer.Serialize(data)));
        }
    }

    private async Task<Dictionary<string, string>> Data(Order order, CancellationToken cancellationToken)
    {
        var point = await catalog.FindPickupPoint(order.PickupPointId, cancellationToken)
            ?? throw new NotFoundException(nameof(PickupPoint), order.PickupPointId);
        var english = order.LanguageCode == EmailLanguage.English;
        var culture = CultureInfo.GetCultureInfo(order.LanguageCode);
        return new Dictionary<string, string>
        {
            ["reservationCode"] = order.ReservationCode.Value,
            ["holderName"] = order.Holder.FullName,
            ["collectedBy"] = order.PickupFullName ?? order.Holder.FullName,
            ["pickupPointName"] = point.Name,
            ["pickupPointAddress"] = point.Address.Contains(point.MunicipalityName, StringComparison.OrdinalIgnoreCase)
                ? point.Address
                : $"{point.Address}, {point.MunicipalityName}",
            ["pickupPointDirections"] = point.Directions ?? string.Empty,
            ["pickupPointPhone"] = point.Phone ?? string.Empty,
            ["openingHours"] = Describe(point.OpeningHours, english, culture),
            ["pickupFrom"] = order.PickupAvailableFrom is { } from
                ? clock.ToBusinessTime(from).ToString(english ? "MMMM d, HH:mm" : "d 'de' MMMM, HH:mm", culture)
                : string.Empty,
            ["emptyCylinders"] = order.ExpectedReturnedCylindersQuantity > 0
                ? order.ExpectedReturnedCylindersQuantity.ToString(CultureInfo.InvariantCulture)
                : string.Empty,
        };
    }

    /// <summary>Junta los días seguidos con el mismo horario: «lunes a viernes de 08:00 a 16:00; sábado de 08:00 a 12:00».</summary>
    private static string Describe(IReadOnlyList<OpeningHourDto> hours, bool english, CultureInfo culture)
    {
        var groups = new List<(OpeningHourDto First, OpeningHourDto Last)>();
        foreach (var day in hours)
        {
            if (groups.Count > 0 && groups[^1].Last is var last && last.WeekDay + 1 == day.WeekDay && last.OpensAt == day.OpensAt && last.ClosesAt == day.ClosesAt)
            {
                groups[^1] = (groups[^1].First, day);
            }
            else
            {
                groups.Add((day, day));
            }
        }

        var (from, to) = english ? ("from", "to") : ("de", "a");
        return string.Join("; ", groups.Select(group =>
        {
            var days = group.First == group.Last ? Name(group.First.WeekDay) : $"{Name(group.First.WeekDay)} {to} {Name(group.Last.WeekDay)}";
            return $"{days} {from} {group.First.OpensAt} {to} {group.First.ClosesAt}";
        }));

        string Name(WeekDay day) => culture.DateTimeFormat.GetDayName((DayOfWeek)((int)day % 7));
    }
}
