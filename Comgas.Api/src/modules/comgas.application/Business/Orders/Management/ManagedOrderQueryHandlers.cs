using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain.Contracts;
using Comgas.Domain.Orders;
using Microsoft.Extensions.Logging;

namespace Comgas.Application.Business.Orders.Management;

public sealed class GetOrdersByFiltersQueryHandler(IManagedOrderReadRepository orders, ManagedOrderAccess access) : QueryHandler<GetOrdersByFiltersQuery, PageDto<ManagedOrderSummaryDto>>
{
    public override async Task<PageDto<ManagedOrderSummaryDto>> Handle(GetOrdersByFiltersQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return await orders.GetPage(query, await access.GetPickupPointLimit(cancellationToken), cancellationToken);
    }
}

public sealed class GetOrderStatusCountsQueryHandler(IManagedOrderReadRepository orders, ManagedOrderAccess access) : QueryHandler<GetOrderStatusCountsQuery, IReadOnlyList<OrderStatusCountDto>>
{
    public override async Task<IReadOnlyList<OrderStatusCountDto>> Handle(GetOrderStatusCountsQuery query, CancellationToken cancellationToken) =>
        await orders.GetStatusCounts(await access.GetPickupPointLimit(cancellationToken), cancellationToken);
}

public sealed class GetOrderPickupPointsQueryHandler(IManagedOrderReadRepository orders, ManagedOrderAccess access) : QueryHandler<GetOrderPickupPointsQuery, IReadOnlyList<OrderPickupPointDto>>
{
    public override async Task<IReadOnlyList<OrderPickupPointDto>> Handle(GetOrderPickupPointsQuery query, CancellationToken cancellationToken) =>
        await orders.GetPickupPoints(await access.GetPickupPointLimit(cancellationToken), cancellationToken);
}

/// <summary>
/// La ficha trae el carné y el teléfono del titular: cada lectura queda en el registro de la API, con el usuario que la
/// hace (lo añade el contexto de registro de la petición).
/// </summary>
public sealed partial class GetManagedOrderByReservationCodeQueryHandler(
    ManagedOrderAccess orders,
    IContractRepository contracts,
    ManagedOrderDetailMapper mapper,
    ILogger<GetManagedOrderByReservationCodeQueryHandler> logger)
    : QueryHandler<GetManagedOrderByReservationCodeQuery, ManagedOrderDetailDto>
{
    public override async Task<ManagedOrderDetailDto> Handle(GetManagedOrderByReservationCodeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var order = await orders.Get(query.ReservationCode, cancellationToken);

        var contract = await contracts.GetById(order.ContractId, cancellationToken);

        LogRead(logger, order.ReservationCode.Value);
        return await mapper.Map(order, contract, cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Management read of order {ReservationCode}")]
    private static partial void LogRead(ILogger logger, string reservationCode);
}
