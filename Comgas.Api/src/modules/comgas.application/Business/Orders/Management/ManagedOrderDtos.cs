using Comgas.Application.Business.Catalog;
using Comgas.Domain.Contracts;
using Comgas.Domain.Orders;

namespace Comgas.Application.Business.Orders.Management;

/// <summary>Fila del listado de pedidos del panel.</summary>
public sealed record ManagedOrderSummaryDto(
    string ReservationCode,
    OrderStatus Status,
    DateTime CreatedAt,
    DateTime? PaidAt,
    DateTime? PickupAvailableFrom,
    string ContractNumber,
    CustomerSegment Segment,
    string HolderFullName,
    string HolderPhone,
    string PickupPointName,
    string ProductsSummary,
    MoneyDto Total,
    bool IsNotCollected,
    IReadOnlyList<OrderStatus> AllowedStatuses,
    int RowVersion);

public sealed record ManagedOrderSummaryPageDto(int PageIndex, int TotalCount, int TotalPages, IReadOnlyList<ManagedOrderSummaryDto> Items);

/// <summary>Cuántos pedidos hay en un estado y cuántos de ellos llevan más de 72 horas sin recoger.</summary>
public sealed record OrderStatusCountDto(OrderStatus Status, int OrdersQuantity, int NotCollectedQuantity);

/// <summary>Titular completo: para cotejar el carné en la entrega y contactar si no recoge.</summary>
public sealed record ManagedOrderHolderDto(string HolderFullName, string NationalId, string Phone, string Email, string Address);

/// <summary>Quién recoge, con el carné completo para cotejarlo en la entrega.</summary>
public sealed record ManagedOrderPickupPersonDto(string FullName, string NationalId, bool IsHolder);

public sealed record ManagedOrderPayerDto(string FullName, string Email, string? Phone, string CountryId, Guid? CustomerUserId);

/// <summary>Ficha completa del pedido para el gestor: lo que ve el pagador más los datos sin enmascarar.</summary>
public sealed record ManagedOrderDetailDto(
    string ReservationCode,
    OrderStatus Status,
    DateTime CreatedAt,
    DateTime? PaidAt,
    DateTime? PickupAvailableFrom,
    bool IsNotCollected,
    DateTime? DeliveredAt,
    DateTime? CancelledAt,
    OrderContractDto Contract,
    PickupPointDto? PickupPoint,
    bool HasPickupCode,
    OrderPayerDto Payer,
    OrderPickupPersonDto PickupPerson,
    IReadOnlyList<OrderLineDto> Lines,
    MoneyDto Subtotal,
    MoneyDto Total,
    int ExpectedReturnedCylindersQuantity,
    IReadOnlyList<TimelineEventDto> Timeline,
    bool CanRetryPayment,
    Guid ContractId,
    ManagedOrderHolderDto Holder,
    ManagedOrderPayerDto FullPayer,
    ManagedOrderPickupPersonDto FullPickupPerson,
    IReadOnlyList<OrderStatus> AllowedStatuses,
    int RowVersion);
