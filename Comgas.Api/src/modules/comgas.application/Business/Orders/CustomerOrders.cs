using System.ComponentModel.DataAnnotations;
using Comgas.Application.Business.Catalog;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain.Contracts;
using Comgas.Domain.Orders;

namespace Comgas.Application.Business.Orders;

/// <summary>Fila de «Mis pedidos».</summary>
public sealed record OrderSummaryDto(
    string ReservationCode,
    DateTime CreatedAt,
    OrderStatus Status,
    string ContractNumber,
    string MunicipalityName,
    MoneyDto Total,
    int ItemsQuantity);

public sealed record OrderSummaryPageDto(int PageIndex, int TotalCount, int TotalPages, IReadOnlyList<OrderSummaryDto> Items);

/// <summary>Lecturas de los pedidos de un cliente, con proyecciones y sin seguimiento de cambios.</summary>
public interface ICustomerOrderReadRepository : IReadOnlyRepository
{
    Task<OrderSummaryPageDto> GetPage(Guid userId, GetOrdersByCustomerQuery query, CancellationToken cancellationToken);
}

/// <summary>GET ~/orders: los pedidos hechos con la cuenta del cliente, del más reciente al más antiguo.</summary>
public sealed record GetOrdersByCustomerQuery : Query<OrderSummaryPageDto>
{
    public OrderStatus? Status { get; init; }

    [Range(0, int.MaxValue)]
    public int PageIndex { get; init; }

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;
}

public sealed class GetOrdersByCustomerQueryHandler(ICustomerOrderReadRepository orders, IUserContextProvider users)
    : QueryHandler<GetOrdersByCustomerQuery, OrderSummaryPageDto>
{
    public override Task<OrderSummaryPageDto> Handle(GetOrdersByCustomerQuery query, CancellationToken cancellationToken)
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
    IOrderRepository orders,
    IContractRepository contracts,
    IUserContextProvider users,
    OrderDetailMapper mapper) : QueryHandler<GetOrderByReservationCodeQuery, OrderDetailDto>
{
    public override async Task<OrderDetailDto> Handle(GetOrderByReservationCodeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var order = ReservationCode.TryParse(query.ReservationCode, out var code)
            ? await orders.FindByReservationCode(code, cancellationToken)
            : null;
        var isOwner = order?.CustomerUserId is { } owner && owner == users.UserId;
        if (order is null || (!isOwner && !order.AcceptsAccessToken(query.AccessToken)))
        {
            throw new NotFoundException("Order", query.ReservationCode);
        }

        var contract = await contracts.GetById(order.ContractId, cancellationToken);
        return await mapper.Map(order, contract, cancellationToken);
    }
}
