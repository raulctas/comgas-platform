using Comgas.Application.Business.Catalog;
using Comgas.Domain.Orders;
using Comgas.Domain.Products;

namespace Comgas.Application.Business.Orders;

public sealed record OrderLineDto(Guid ProductId, string Slug, LocalizedTextDto Name, ProductType Type, MoneyDto UnitPrice, int ItemsQuantity, MoneyDto LineTotal);

public sealed record TimelineEventDto(DateTime OccurredAt, string Type, OrderStatus? Status, string? Note, string? CreatedByName = null);

public sealed record OrderContractDto(string ContractNumber);

public sealed record OrderPayerDto(string FullName, string EmailMasked);

/// <summary>Quién recoge, con el carné enmascarado. ContactId: el contacto del que salió, para repetir el pedido.</summary>
public sealed record OrderPickupPersonDto(Guid? ContactId, string FullName, string NationalIdMasked, string Phone);

/// <summary>Lo que ve el pagador de su pedido (GET ~/orders/{código} y respuesta de la compra).</summary>
public sealed record OrderDetailDto(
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
    DateTime? PaymentDueAt,
    MoneyDto Refunded,
    MoneyDto Refundable);

/// <summary>Respuesta de POST ~/orders: el token de acceso solo viaja aquí (vacío si la compra se repite).</summary>
public sealed record PlacedOrderDto(string ReservationCode, string AccessToken, MoneyDto Total, OrderDetailDto Order);
