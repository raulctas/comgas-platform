using System.ComponentModel.DataAnnotations;
using Comgas.Application.Business.Sales;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Complaints;

namespace Comgas.Application.Business.Complaints;

/// <summary>GET ~/management/complaints: las quejas y sugerencias, las más recientes primero.</summary>
public sealed record GetComplaintsQuery : Query<ComplaintPageDto>
{
    /// <summary>Sin él, las de todos los puntos y las que no son de ninguno.</summary>
    public Guid? PickupPointId { get; init; }

    [EnumDataType(typeof(ComplaintStatus))]
    public ComplaintStatus? Status { get; init; }

    [Range(0, int.MaxValue)]
    public int PageIndex { get; init; }

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;
}

/// <param name="ComplaintId">Id.</param>
/// <param name="TrackingCode">El número que tiene quien la envió.</param>
/// <param name="Type">Queja o sugerencia.</param>
/// <param name="Status">Sin responder o respondida.</param>
/// <param name="PickupPointName">null si no es sobre un punto.</param>
/// <param name="ReservationCode">El código que escribió.</param>
/// <param name="HasOrder">Si ese código es de un pedido.</param>
/// <param name="Message">Lo que cuenta.</param>
/// <param name="SenderName">Quién la envía.</param>
/// <param name="SenderEmail">A dónde se le responde.</param>
/// <param name="CreatedAt">Cuándo llegó.</param>
/// <param name="AnsweredAt">Cuándo se marcó como respondida.</param>
/// <param name="AnsweredByName">Quién la marcó.</param>
public sealed record ComplaintDto(
    Guid ComplaintId,
    string TrackingCode,
    ComplaintType Type,
    ComplaintStatus Status,
    string? PickupPointName,
    string? ReservationCode,
    bool HasOrder,
    string Message,
    string SenderName,
    string SenderEmail,
    DateTime CreatedAt,
    DateTime? AnsweredAt,
    string? AnsweredByName);

public sealed record ComplaintPageDto(int PageIndex, int TotalCount, int TotalPages, IReadOnlyList<ComplaintDto> Items);

/// <summary>GET ~/management/complaints/statistics: cuántas ha habido de cada punto en las últimas semanas o meses, con el actual.</summary>
public sealed record GetComplaintStatisticsQuery : Query<IReadOnlyList<PickupPointComplaintsDto>>
{
    [EnumDataType(typeof(SalesPeriodUnit))]
    public SalesPeriodUnit Unit { get; init; }

    [Range(1, GetSalesStatisticsQuery.MaxPeriods)]
    public int Periods { get; init; } = GetSalesStatisticsQuery.MaxPeriods;
}

/// <param name="PickupPointId">null: las que no son sobre un punto.</param>
/// <param name="PickupPointName">null: las que no son sobre un punto.</param>
/// <param name="ComplaintsQuantity">Quejas.</param>
/// <param name="SuggestionsQuantity">Sugerencias.</param>
/// <param name="OpenQuantity">Quejas y sugerencias sin responder.</param>
public sealed record PickupPointComplaintsDto(Guid? PickupPointId, string? PickupPointName, int ComplaintsQuantity, int SuggestionsQuantity, int OpenQuantity);

/// <summary>Lo justo de cada una para contarlas.</summary>
public sealed record ComplaintSummary(DateTime CreatedAt, ComplaintType Type, ComplaintStatus Status, Guid? PickupPointId, string? PickupPointName);

public interface IComplaintReadRepository
{
    Task<ComplaintPageDto> GetPage(GetComplaintsQuery filter, CancellationToken cancellationToken);

    Task<IReadOnlyList<ComplaintSummary>> GetSince(DateTime since, CancellationToken cancellationToken);
}

public sealed class GetComplaintsQueryHandler(IComplaintReadRepository complaints) : QueryHandler<GetComplaintsQuery, ComplaintPageDto>
{
    public override Task<ComplaintPageDto> Handle(GetComplaintsQuery query, CancellationToken cancellationToken) =>
        complaints.GetPage(query, cancellationToken);
}

public sealed class GetComplaintStatisticsQueryHandler(IComplaintReadRepository complaints, IDateTimeProvider clock)
    : QueryHandler<GetComplaintStatisticsQuery, IReadOnlyList<PickupPointComplaintsDto>>
{
    public override async Task<IReadOnlyList<PickupPointComplaintsDto>> Handle(GetComplaintStatisticsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var start = query.Unit.Shift(query.Unit.StartOf(clock.ToBusinessTime(clock.UtcNow)), 1 - query.Periods);

        // Un día de margen: el inicio es en la hora de Cuba, y aquí se pide en UTC.
        var items = await complaints.GetSince(start.AddDays(-1), cancellationToken);
        return [.. items.Where(item => clock.ToBusinessTime(item.CreatedAt) >= start)
            .GroupBy(item => (item.PickupPointId, item.PickupPointName))
            .Select(group => new PickupPointComplaintsDto(
                group.Key.PickupPointId,
                group.Key.PickupPointName,
                group.Count(item => item.Type == ComplaintType.Complaint),
                group.Count(item => item.Type == ComplaintType.Suggestion),
                group.Count(item => item.Status == ComplaintStatus.Open)))
            .OrderByDescending(point => point.ComplaintsQuantity)
            .ThenByDescending(point => point.SuggestionsQuantity)
            .ThenBy(point => point.PickupPointName, StringComparer.Ordinal)];
    }
}
