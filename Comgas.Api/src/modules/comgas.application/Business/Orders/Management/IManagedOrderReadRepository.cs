using Comgas.BuildingBlocks.Domain.Persistence;

namespace Comgas.Application.Business.Orders.Management;

/// <summary>Lecturas de pedidos para el panel, con proyecciones y sin seguimiento de cambios. pickupPointLimit: los puntos que se ven; null, todos.</summary>
public interface IManagedOrderReadRepository : IReadOnlyRepository
{
    Task<ManagedOrderSummaryPageDto> GetPage(GetOrdersByFiltersQuery filter, IReadOnlyCollection<Guid>? pickupPointLimit, CancellationToken cancellationToken);

    Task<IReadOnlyList<OrderStatusCountDto>> GetStatusCounts(IReadOnlyCollection<Guid>? pickupPointLimit, CancellationToken cancellationToken);

    Task<IReadOnlyList<OrderPickupPointDto>> GetPickupPoints(IReadOnlyCollection<Guid>? pickupPointLimit, CancellationToken cancellationToken);
}
