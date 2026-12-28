using System.ComponentModel.DataAnnotations;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.Domain.Orders;

namespace Comgas.Application.Business.Orders.Management;

/// <summary>Orden del listado de pedidos del panel.</summary>
public enum ManagedOrderSort
{
    CreatedAt,
    PaidAt,
}

public enum SortDirection
{
    Desc,
    Asc,
}

/// <summary>GET ~/management/orders: pedidos filtrados y paginados.</summary>
public sealed record GetOrdersByFiltersQuery : Query<PageDto<ManagedOrderSummaryDto>>
{
    public IReadOnlyList<OrderStatus>? Statuses { get; init; }

    [StringLength(60)]
    public string? Search { get; init; }

    /// <summary>Solo los que se recogen en este punto.</summary>
    public Guid? PickupPointId { get; init; }

    /// <summary>True: solo los que llevan más de 72 horas sin recoger; false: solo los demás.</summary>
    public bool? IsNotCollected { get; init; }

    /// <summary>True: solo los que llevan más de 48 horas pagados o en almacén; false: solo los demás.</summary>
    public bool? IsDelayed { get; init; }

    /// <summary>True: solo los cancelados con dinero por devolver; false: solo los demás.</summary>
    public bool? IsRefundPending { get; init; }

    [Range(0, int.MaxValue)]
    public int PageIndex { get; init; }

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;

    public ManagedOrderSort SortBy { get; init; } = ManagedOrderSort.CreatedAt;

    public SortDirection SortDirection { get; init; } = SortDirection.Desc;
}

/// <summary>GET ~/management/orders/status-counts: cuántos pedidos hay en cada estado (solo los estados con pedidos).</summary>
public sealed record GetOrderStatusCountsQuery : Query<IReadOnlyList<OrderStatusCountDto>>;

/// <summary>GET ~/management/orders/pickup-points: todos los puntos, también los cerrados y los que no tienen pedidos, para filtrar; para un gestor, todos los suyos.</summary>
public sealed record GetOrderPickupPointsQuery : Query<IReadOnlyList<OrderPickupPointDto>>;

/// <summary>GET ~/management/orders/{código}: ficha completa del pedido.</summary>
public sealed record GetManagedOrderByReservationCodeQuery(string ReservationCode) : Query<ManagedOrderDetailDto>;
