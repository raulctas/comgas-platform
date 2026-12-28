using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Time;

namespace Comgas.Application.Business.Sales;

public sealed class GetSalesQuotasQueryHandler(ISalesReadRepository sales, IDateTimeProvider clock) : QueryHandler<GetSalesQuotasQuery, IReadOnlyList<SalesQuotaDto>>
{
    public override Task<IReadOnlyList<SalesQuotaDto>> Handle(GetSalesQuotasQuery query, CancellationToken cancellationToken) =>
        sales.GetQuotas(clock.Today, cancellationToken);
}

public sealed class GetSalesQuotaChangesQueryHandler(ISalesReadRepository sales) : QueryHandler<GetSalesQuotaChangesQuery, IReadOnlyList<SalesQuotaChangeDto>>
{
    public override Task<IReadOnlyList<SalesQuotaChangeDto>> Handle(GetSalesQuotaChangesQuery query, CancellationToken cancellationToken) =>
        sales.GetQuotaChanges(GetSalesQuotaChangesQuery.MaxChanges, cancellationToken);
}

public sealed class GetPickupPointSalesQueryHandler(ISalesReadRepository sales, IDateTimeProvider clock) : QueryHandler<GetPickupPointSalesQuery, IReadOnlyList<PickupPointSalesDto>>
{
    public override Task<IReadOnlyList<PickupPointSalesDto>> Handle(GetPickupPointSalesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var (since, until) = clock.Range(query.From, query.To);
        return sales.GetPickupPointSales(since, until, cancellationToken);
    }
}
