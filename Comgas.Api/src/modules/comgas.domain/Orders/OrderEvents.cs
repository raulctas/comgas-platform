using Comgas.BuildingBlocks.Domain.Events;

namespace Comgas.Domain.Orders;

/// <summary>El gestor ha pasado el pedido a otro estado: se avisa al cliente por correo.</summary>
public sealed record ChangedOrderStatusDomainEvent(Guid OrderId, OrderStatus Status, DateTime OccurredAt) : DomainEvent(OccurredAt);

/// <summary>El pedido lleva 72 horas listo y nadie lo ha recogido: se avisa al cliente por correo.</summary>
public sealed record NotCollectedOrderDomainEvent(Guid OrderId, DateTime OccurredAt) : DomainEvent(OccurredAt);
