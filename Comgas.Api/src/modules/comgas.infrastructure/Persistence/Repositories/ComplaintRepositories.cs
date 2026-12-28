using Comgas.Application.Business.Complaints;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.Domain.Complaints;
using Comgas.Domain.Orders;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Infrastructure.Persistence.Repositories;

public sealed class ComplaintRepository(ComgasDbContext context) : EfRepository<Complaint>(context), IComplaintRepository;

/// <summary>Consultas, quejas y sugerencias para la dirección, sin seguimiento de cambios.</summary>
public sealed class ComplaintReadRepository(ComgasDbContext context) : IComplaintReadRepository
{
    public async Task<PageDto<ComplaintDto>> GetPage(GetComplaintsQuery filter, DateTime since, DateTime until, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var filtered = context.Set<Complaint>().AsNoTracking().Where(complaint =>
            complaint.CreatedAt >= since && complaint.CreatedAt < until
            && (filter.PickupPointId == null || complaint.PickupPointId == filter.PickupPointId)
            && (filter.Type == null || complaint.Type == filter.Type)
            && (filter.Status == null || complaint.Status == filter.Status));
        var totalCount = await filtered.CountAsync(cancellationToken);
        var page = filtered.OrderByDescending(complaint => complaint.CreatedAt).ThenByDescending(complaint => complaint.Id)
            .Skip(filter.PageIndex * filter.PageSize).Take(filter.PageSize);

        // Sin filtros: salen también los nombres de puntos y cuentas ya eliminados.
        var rows = await (
            from complaint in page
            join point in context.Set<PickupPoint>().AsNoTracking() on complaint.PickupPointId equals (Guid?)point.Id into points
            from point in points.DefaultIfEmpty()
            join user in context.Set<User>().AsNoTracking() on complaint.AnsweredBy equals (Guid?)user.Id into users
            from user in users.DefaultIfEmpty()
            orderby complaint.CreatedAt descending, complaint.Id descending
            select new
            {
                Complaint = complaint,
                PointName = point!.Name,
                AnsweredByName = user!.FullName,
                HasOrder = context.Set<Order>().Any(order => order.ReservationCode == complaint.ReservationCode),
            }).IgnoreQueryFilters().ToListAsync(cancellationToken);
        return new PageDto<ComplaintDto>(filter.PageIndex, filter.PageSize, totalCount, [.. rows.Select(row => new ComplaintDto(
            row.Complaint.Id,
            row.Complaint.TrackingCode,
            row.Complaint.Type,
            row.Complaint.Status,
            row.PointName,
            row.Complaint.ReservationCode?.Value,
            row.HasOrder,
            row.Complaint.Message,
            row.Complaint.SenderName,
            row.Complaint.SenderEmail,
            row.Complaint.CreatedAt,
            row.Complaint.AnsweredAt,
            row.AnsweredByName))]);
    }

    public async Task<IReadOnlyList<ComplaintSummary>> GetBetween(DateTime since, DateTime until, CancellationToken cancellationToken) =>
        await (
            from complaint in context.Set<Complaint>().AsNoTracking()
            join point in context.Set<PickupPoint>().AsNoTracking() on complaint.PickupPointId equals (Guid?)point.Id into points
            from point in points.DefaultIfEmpty()
            where complaint.CreatedAt >= since && complaint.CreatedAt < until && complaint.Type != ComplaintType.Contact
            select new ComplaintSummary(complaint.Type, complaint.Status, complaint.PickupPointId, point!.Name))
            .IgnoreQueryFilters().ToListAsync(cancellationToken);
}
