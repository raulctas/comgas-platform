using Comgas.BuildingBlocks.Domain.Persistence;

namespace Comgas.Application.Business.Orders.Management;

/// <summary>Lecturas de pedidos para el panel, con proyecciones y sin seguimiento de cambios. pickupPointLimit: el único punto que se ve; null, todos.</summary>
public interface IManagedOrderReadRepository : IReadOnlyRepository
{
    Task<ManagedOrderSummaryPageDto> GetPage(GetOrdersByFiltersQuery filter, Guid? pickupPointLimit, CancellationToken cancellationToken);

    Task<IReadOnlyList<OrderStatusCountDto>> GetStatusCounts(Guid? pickupPointLimit, CancellationToken cancellationToken);

    Task<IReadOnlyList<OrderPickupPointDto>> GetPickupPoints(Guid? pickupPointLimit, CancellationToken cancellationToken);
}
