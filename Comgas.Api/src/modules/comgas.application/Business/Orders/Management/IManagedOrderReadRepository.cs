using Comgas.BuildingBlocks.Domain.Persistence;

namespace Comgas.Application.Business.Orders.Management;

/// <summary>Lecturas de pedidos para el panel, con proyecciones y sin seguimiento de cambios.</summary>
public interface IManagedOrderReadRepository : IReadOnlyRepository
{
    Task<ManagedOrderSummaryPageDto> GetPage(GetOrdersByFiltersQuery filter, CancellationToken cancellationToken);

    Task<IReadOnlyList<OrderStatusCountDto>> GetStatusCounts(CancellationToken cancellationToken);

    Task<IReadOnlyList<OrderPickupPointDto>> GetPickupPoints(CancellationToken cancellationToken);
}
