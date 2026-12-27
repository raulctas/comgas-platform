using Comgas.BuildingBlocks.Domain.Events;

namespace Comgas.Domain.Orders;

/// <summary>Un pedido nuevo que descuenta del cupo de su punto.</summary>
public sealed record PlacedOrderDomainEvent(Guid OrderId, DateTime OccurredAt) : DomainEvent(OccurredAt);

/// <summary>El gestor ha pasado el pedido a otro estado: se avisa al cliente por correo.</summary>
public sealed record ChangedOrderStatusDomainEvent(Guid OrderId, OrderStatus Status, DateTime OccurredAt) : DomainEvent(OccurredAt);

/// <summary>El pedido lleva 72 horas listo y nadie lo ha recogido: se avisa al cliente por correo.</summary>
public sealed record NotCollectedOrderDomainEvent(Guid OrderId, DateTime OccurredAt) : DomainEvent(OccurredAt);

/// <summary>La pasarela ha cobrado el pedido: se envía el código de recogida y se avisa a la Dirección Comercial.</summary>
public sealed record PaidOrderDomainEvent(Guid OrderId, string PaymentReference, DateTime OccurredAt) : DomainEvent(OccurredAt);

/// <summary>El pedido se ha entregado en el punto: se confirma por correo.</summary>
public sealed record DeliveredOrderDomainEvent(Guid OrderId, DateTime OccurredAt) : DomainEvent(OccurredAt);

/// <summary>El equipo ha cancelado el pedido.</summary>
/// <param name="WasPaid">Si ya se había pagado: hay dinero que devolver.</param>
public sealed record CancelledOrderDomainEvent(Guid OrderId, bool WasPaid, DateTime OccurredAt) : DomainEvent(OccurredAt);

/// <summary>Se ha devuelto dinero del pedido: se avisa a quien pagó.</summary>
public sealed record RefundedOrderDomainEvent(Guid OrderId, decimal Amount, DateTime OccurredAt) : DomainEvent(OccurredAt);

/// <summary>El pedido se ha cancelado porque nadie lo ha pagado a tiempo.</summary>
public sealed record ExpiredOrderDomainEvent(Guid OrderId, DateTime OccurredAt) : DomainEvent(OccurredAt);
