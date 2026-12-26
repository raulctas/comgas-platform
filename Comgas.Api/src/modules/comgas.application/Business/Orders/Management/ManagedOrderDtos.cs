using Comgas.Application.Business.Catalog;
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
    string HolderFullName,
    string PickupFullName,
    string PickupPhone,
    string PickupPointName,
    string ProductsSummary,
    MoneyDto Total,
    bool IsNotCollected,
    bool IsDelayed,
    DateTime StatusSince,
    LastContactDto? LastContact,
    MoneyDto? PendingRefund,
    IReadOnlyList<OrderStatus> AllowedStatuses,
    bool IsTest,
    int RowVersion);

/// <summary>El último intento de hablar con quien recoge.</summary>
public sealed record LastContactDto(DateTime OccurredAt, ContactResult Result);

public sealed record ContactAttemptDto(DateTime OccurredAt, ContactChannel Channel, ContactResult Result, string? Note, string? CreatedByName);

public sealed record ManagedOrderSummaryPageDto(int PageIndex, int TotalCount, int TotalPages, IReadOnlyList<ManagedOrderSummaryDto> Items);

/// <summary>Cuántos pedidos hay en un estado, cuántos llevan más de 72 horas sin recoger, cuántos están atascados y cuántos tienen dinero por devolver. Sin los de prueba.</summary>
public sealed record OrderStatusCountDto(OrderStatus Status, int OrdersQuantity, int NotCollectedQuantity, int DelayedQuantity, int RefundPendingQuantity);

/// <summary>Un punto con pedidos, para filtrar el listado.</summary>
public sealed record OrderPickupPointDto(Guid PickupPointId, string Name);

/// <summary>El cliente, con los datos de su contrato al comprar.</summary>
public sealed record ManagedOrderHolderDto(string HolderFullName, string? NationalId, string? Phone, string Email, string? Address);

/// <summary>Quién recoge: el carné completo para cotejarlo en la entrega y el teléfono para llamar si no viene.</summary>
public sealed record ManagedOrderPickupPersonDto(string FullName, string NationalId, string Phone);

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
    OrderPickupPersonDto? Messenger,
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
    ManagedOrderPickupPersonDto? FullMessenger,
    bool IsDelayed,
    DateTime StatusSince,
    IReadOnlyList<ContactAttemptDto> ContactAttempts,
    IReadOnlyList<OrderStatus> AllowedStatuses,
    IReadOnlyList<string> ReplaceableCylinders,
    bool CanBeCancelled,
    MoneyDto Refunded,
    MoneyDto Refundable,
    bool IsTest,
    int RowVersion);
