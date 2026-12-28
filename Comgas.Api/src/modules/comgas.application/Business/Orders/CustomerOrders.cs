using System.ComponentModel.DataAnnotations;
using Comgas.Application.Business.Catalog;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain.Contracts;
using Comgas.Domain.Orders;

namespace Comgas.Application.Business.Orders;

/// <summary>Un producto de un pedido en «Mis pedidos», con el nombre que tenía al comprarlo.</summary>
public sealed record OrderSummaryLineDto(LocalizedTextDto Name, int ItemsQuantity);

/// <summary>Fila de «Mis pedidos».</summary>
public sealed record OrderSummaryDto(
    string ReservationCode,
    DateTime CreatedAt,
    OrderStatus Status,
    string PickupPointName,
    string PickupFullName,
    MoneyDto Total,
    int ItemsQuantity,
    IReadOnlyList<OrderSummaryLineDto> Lines);

/// <summary>Lecturas de los pedidos de un cliente, con proyecciones y sin seguimiento de cambios.</summary>
public interface ICustomerOrderReadRepository : IReadOnlyRepository
{
    Task<PageDto<OrderSummaryDto>> GetPage(Guid userId, GetOrdersByCustomerQuery query, CancellationToken cancellationToken);
}

/// <summary>GET ~/orders: los pedidos hechos con la cuenta del cliente, del más reciente al más antiguo si no se pide al revés.</summary>
public sealed record GetOrdersByCustomerQuery : Query<PageDto<OrderSummaryDto>>
{
    public OrderStatus? Status { get; init; }

    /// <summary>true: entregados, cancelados y devueltos; false: los demás; sin él, todos.</summary>
    public bool? IsClosed { get; init; }

    public bool OldestFirst { get; init; }

    [Range(0, int.MaxValue)]
    public int PageIndex { get; init; }

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;
}

public sealed class GetOrdersByCustomerQueryHandler(ICustomerOrderReadRepository orders, IUserContextProvider users)
    : QueryHandler<GetOrdersByCustomerQuery, PageDto<OrderSummaryDto>>
{
    public override Task<PageDto<OrderSummaryDto>> Handle(GetOrdersByCustomerQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return orders.GetPage(users.GetRequiredUserId(), query, cancellationToken);
    }
}

/// <summary>
/// GET ~/orders/{código}: el detalle para quien lo compró, con su sesión o con el token de acceso del pedido. Un pedido
/// ajeno responde 404, igual que uno que no existe.
/// </summary>
public sealed record GetOrderByReservationCodeQuery(string ReservationCode, string? AccessToken) : Query<OrderDetailDto>;

public sealed class GetOrderByReservationCodeQueryHandler(
    OrderAccess access,
    IContractRepository contracts,
    OrderDetailMapper mapper) : QueryHandler<GetOrderByReservationCodeQuery, OrderDetailDto>
{
    public override async Task<OrderDetailDto> Handle(GetOrderByReservationCodeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var order = await access.Find(query.ReservationCode, query.AccessToken, cancellationToken);
        var contract = await contracts.GetById(order.ContractId, cancellationToken);
        return await mapper.Map(order, contract, cancellationToken);
    }
}
