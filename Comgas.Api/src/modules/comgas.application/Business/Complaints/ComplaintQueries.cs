using System.ComponentModel.DataAnnotations;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Complaints;

namespace Comgas.Application.Business.Complaints;

/// <summary>GET ~/management/complaints: las consultas, quejas y sugerencias, las más recientes primero.</summary>
public sealed record GetComplaintsQuery : Query<PageDto<ComplaintDto>>, IValidatableObject
{
    /// <summary>Sin él, las de todos los puntos y las que no son de ninguno.</summary>
    public Guid? PickupPointId { get; init; }

    [EnumDataType(typeof(ComplaintType))]
    public ComplaintType? Type { get; init; }

    [EnumDataType(typeof(ComplaintStatus))]
    public ComplaintStatus? Status { get; init; }

    /// <summary>Solo las que llegaron desde ese día de Cuba.</summary>
    public DateOnly? From { get; init; }

    /// <summary>Solo las que llegaron hasta ese día, incluido.</summary>
    public DateOnly? To { get; init; }

    [Range(0, int.MaxValue)]
    public int PageIndex { get; init; }

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) => BusinessDays.Validate(From, To);
}

/// <param name="ComplaintId">Id.</param>
/// <param name="TrackingCode">El número que tiene quien la envió.</param>
/// <param name="Type">Consulta, queja o sugerencia.</param>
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

/// <summary>GET ~/management/complaints/statistics: cuántas quejas y sugerencias ha habido de cada punto entre dos fechas; sin ellas, desde el principio.</summary>
public sealed record GetComplaintStatisticsQuery : Query<IReadOnlyList<PickupPointComplaintsDto>>, IValidatableObject
{
    /// <summary>Solo las que llegaron desde ese día de Cuba.</summary>
    public DateOnly? From { get; init; }

    /// <summary>Solo las que llegaron hasta ese día, incluido.</summary>
    public DateOnly? To { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) => BusinessDays.Validate(From, To);
}

/// <param name="PickupPointId">null: las que no son sobre un punto.</param>
/// <param name="PickupPointName">null: las que no son sobre un punto.</param>
/// <param name="ComplaintsQuantity">Quejas.</param>
/// <param name="SuggestionsQuantity">Sugerencias.</param>
/// <param name="OpenQuantity">Quejas y sugerencias sin responder.</param>
public sealed record PickupPointComplaintsDto(Guid? PickupPointId, string? PickupPointName, int ComplaintsQuantity, int SuggestionsQuantity, int OpenQuantity);

/// <summary>Lo justo de cada queja o sugerencia para contarlas.</summary>
public sealed record ComplaintSummary(ComplaintType Type, ComplaintStatus Status, Guid? PickupPointId, string? PickupPointName);

public interface IComplaintReadRepository : IReadOnlyRepository
{
    /// <summary>Las que llegaron entre esas horas (UTC, la última sin incluir), con los demás filtros.</summary>
    Task<PageDto<ComplaintDto>> GetPage(GetComplaintsQuery filter, DateTime since, DateTime until, CancellationToken cancellationToken);

    /// <summary>Solo quejas y sugerencias: las consultas no cuentan en los puntos.</summary>
    Task<IReadOnlyList<ComplaintSummary>> GetBetween(DateTime since, DateTime until, CancellationToken cancellationToken);
}

public sealed class GetComplaintsQueryHandler(IComplaintReadRepository complaints, IDateTimeProvider clock) : QueryHandler<GetComplaintsQuery, PageDto<ComplaintDto>>
{
    public override Task<PageDto<ComplaintDto>> Handle(GetComplaintsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var (since, until) = clock.Range(query.From, query.To);
        return complaints.GetPage(query, since, until, cancellationToken);
    }
}

public sealed class GetComplaintStatisticsQueryHandler(IComplaintReadRepository complaints, IDateTimeProvider clock)
    : QueryHandler<GetComplaintStatisticsQuery, IReadOnlyList<PickupPointComplaintsDto>>
{
    public override async Task<IReadOnlyList<PickupPointComplaintsDto>> Handle(GetComplaintStatisticsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var (since, until) = clock.Range(query.From, query.To);
        var items = await complaints.GetBetween(since, until, cancellationToken);
        return [.. items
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
