using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain.Contracts;
using Comgas.Domain.Orders;
using Microsoft.Extensions.Logging;

namespace Comgas.Application.Business.Orders.Management;

public sealed class GetOrdersByFiltersQueryHandler(IManagedOrderReadRepository orders) : QueryHandler<GetOrdersByFiltersQuery, ManagedOrderSummaryPageDto>
{
    public override Task<ManagedOrderSummaryPageDto> Handle(GetOrdersByFiltersQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return orders.GetPage(query, cancellationToken);
    }
}

public sealed class GetOrderStatusCountsQueryHandler(IManagedOrderReadRepository orders) : QueryHandler<GetOrderStatusCountsQuery, IReadOnlyList<OrderStatusCountDto>>
{
    public override Task<IReadOnlyList<OrderStatusCountDto>> Handle(GetOrderStatusCountsQuery query, CancellationToken cancellationToken) =>
        orders.GetStatusCounts(cancellationToken);
}

public sealed class GetOrderPickupPointsQueryHandler(IManagedOrderReadRepository orders) : QueryHandler<GetOrderPickupPointsQuery, IReadOnlyList<OrderPickupPointDto>>
{
    public override Task<IReadOnlyList<OrderPickupPointDto>> Handle(GetOrderPickupPointsQuery query, CancellationToken cancellationToken) =>
        orders.GetPickupPoints(cancellationToken);
}

/// <summary>
/// La ficha trae el carné y el teléfono del titular: cada lectura queda en el registro de la API, con el usuario que la
/// hace (lo añade el contexto de registro de la petición).
/// </summary>
public sealed partial class GetManagedOrderByReservationCodeQueryHandler(
    IOrderRepository orders,
    IContractRepository contracts,
    ManagedOrderDetailMapper mapper,
    ILogger<GetManagedOrderByReservationCodeQueryHandler> logger)
    : QueryHandler<GetManagedOrderByReservationCodeQuery, ManagedOrderDetailDto>
{
    public override async Task<ManagedOrderDetailDto> Handle(GetManagedOrderByReservationCodeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var order = ReservationCode.TryParse(query.ReservationCode, out var code)
            ? await orders.FindByReservationCode(code, cancellationToken)
            : null;
        if (order is null)
        {
            throw new NotFoundException("Order", query.ReservationCode);
        }

        var contract = await contracts.GetById(order.ContractId, cancellationToken);

        LogRead(logger, order.ReservationCode.Value);
        return await mapper.Map(order, contract, cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Management read of order {ReservationCode}")]
    private static partial void LogRead(ILogger logger, string reservationCode);
}
