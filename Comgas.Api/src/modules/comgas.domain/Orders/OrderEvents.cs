using Comgas.BuildingBlocks.Domain.Events;

namespace Comgas.Domain.Orders;

/// <summary>El gestor ha pasado el pedido a otro estado: se avisa al cliente por correo.</summary>
public sealed record ChangedOrderStatusDomainEvent(Guid OrderId, OrderStatus Status, DateTime OccurredAt) : DomainEvent(OccurredAt);

/// <summary>El pedido lleva 72 horas listo y nadie lo ha recogido: se avisa al cliente por correo.</summary>
public sealed record NotCollectedOrderDomainEvent(Guid OrderId, DateTime OccurredAt) : DomainEvent(OccurredAt);

/// <summary>La pasarela ha cobrado el pedido: se envía el código de recogida y se avisa a la Dirección Comercial.</summary>
public sealed record PaidOrderDomainEvent(Guid OrderId, string PaymentReference, DateTime OccurredAt) : DomainEvent(OccurredAt);

/// <summary>El pedido se ha entregado en el punto: se confirma por correo.</summary>
public sealed record DeliveredOrderDomainEvent(Guid OrderId, DateTime OccurredAt) : DomainEvent(OccurredAt);

/// <summary>El pedido se ha cancelado porque nadie lo ha pagado a tiempo.</summary>
public sealed record ExpiredOrderDomainEvent(Guid OrderId, DateTime OccurredAt) : DomainEvent(OccurredAt);
