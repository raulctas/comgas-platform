using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain.Common;
using Comgas.Domain.Contracts;
using Comgas.Domain.Emails;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;

namespace Comgas.Domain.Orders;

/// <summary>
/// Pedido de un contrato: lo que se compra, dónde se recoge, quién paga y en qué estado está. Nace en Placed al comprar;
/// el pago, la preparación y la entrega lo hacen avanzar.
/// </summary>
public sealed class Order : AggregateRoot, IHasRowVersion
{
    private readonly List<OrderLine> _lines = [];
    private readonly List<OrderEvent> _events = [];

    /// <summary>Para EF Core.</summary>
    private Order()
    {
        ReservationCode = null!;
        Holder = null!;
        Payer = null!;
        AccessTokenHash = string.Empty;
        Subtotal = Money.Dollars(0);
        Total = Money.Dollars(0);
        LanguageCode = EmailLanguage.Spanish;
        TermsVersion = string.Empty;
    }

    private Order(ReservationCode reservationCode, Contract contract, PickupPoint pickupPoint, PayerDetails payer, string accessTokenHash, string? languageCode, string termsVersion, Guid idempotencyKey, Guid? customerUserId)
    {
        ReservationCode = reservationCode;
        ContractId = contract.Id;
        Holder = new HolderSnapshot(contract.HolderFullName, contract.NationalId.Value, contract.Phone.Value, contract.Email, contract.MunicipalityId);
        PickupPointId = pickupPoint.Id;
        Payer = payer;
        AccessTokenHash = accessTokenHash;
        LanguageCode = EmailLanguage.Normalize(languageCode);
        TermsVersion = termsVersion;
        IdempotencyKey = idempotencyKey;
        CustomerUserId = customerUserId;
        Status = OrderStatus.Placed;
        Subtotal = Money.Dollars(0);
        Total = Money.Dollars(0);
    }

    public ReservationCode ReservationCode { get; private set; }

    public Guid ContractId { get; private set; }

    public HolderSnapshot Holder { get; private set; }

    public Guid PickupPointId { get; private set; }

    public PayerDetails Payer { get; private set; }

    /// <summary>Si compró con la cuenta opcional.</summary>
    public Guid? CustomerUserId { get; private set; }

    public string AccessTokenHash { get; private set; }

    /// <summary>El token cifrado, para poner el enlace de seguimiento en los correos posteriores.</summary>
    public string? AccessTokenProtected { get; private set; }

    public OrderStatus Status { get; private set; }

    /// <summary>Cilindros vacíos que el titular tiene que entregar (uno por recarga).</summary>
    public int ExpectedReturnedCylindersQuantity { get; private set; }

    public Money Subtotal { get; private set; }

    public Money Total { get; private set; }

    public string LanguageCode { get; private set; }

    public string TermsVersion { get; private set; }

    public Guid IdempotencyKey { get; private set; }

    /// <summary>Contenido del QR cifrado (Data Protection); null hasta el pago.</summary>
    public string? PickupCodeProtected { get; private set; }

    /// <summary>Código de verificación de 6 caracteres que va debajo del QR.</summary>
    public string? PickupVerificationCode { get; private set; }

    public DateTime? PaidAt { get; private set; }

    public DateTime? PickupAvailableFrom { get; private set; }

    public DateTime? PickupFollowUpAt { get; private set; }

    public DateTime? NotCollectedAt { get; private set; }

    public DateTime? DeliveredAt { get; private set; }

    public DateTime? CancelledAt { get; private set; }

    public int RowVersion { get; private set; }

    public IReadOnlyList<OrderLine> Lines => _lines;

    public IReadOnlyList<OrderEvent> Events => _events;

    /// <summary>
    /// Crea el pedido en Placed. Reglas: al menos una línea; misma divisa; contrato activo; punto activo, en un municipio
    /// con servicio, que ofrece todos los productos; cilindros nuevos hasta el límite del contrato; recargas como mucho
    /// tantas como cilindros tiene. Devuelve el token de acceso, que no se guarda.
    /// </summary>
    public static (Order Order, OrderAccessToken AccessToken) Place(
        ReservationCode reservationCode,
        Contract contract,
        PickupPoint pickupPoint,
        IReadOnlyCollection<(Product Product, int Quantity)> lines,
        int heldCylinders,
        PayerDetails payer,
        string? languageCode,
        string termsVersion,
        Guid idempotencyKey,
        Guid? customerUserId)
    {
        ArgumentNullException.ThrowIfNull(reservationCode);
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(pickupPoint);
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(payer);
        contract.EnsureCanBuy();
        if (lines.Count == 0 || lines.Any(line => line.Quantity < 1))
        {
            throw new ComgasException(ComgasErrors.OrderWithoutLines, "An order has at least one line with one item or more.");
        }

        if (!pickupPoint.IsActive)
        {
            throw new ConflictException(ComgasErrors.PickupPointNotActive, "The pickup point is not active.");
        }

        if (lines.Select(line => line.Product.Price.CurrencyId).Distinct().Count() > 1)
        {
            throw new ComgasException(ComgasErrors.OrderCurrencyMismatch, "All the lines use the same currency.");
        }

        foreach (var (product, quantity) in lines)
        {
            if (!product.IsActive || !pickupPoint.OffersProduct(product.Id))
            {
                throw new ComgasException(
                    ComgasErrors.ProductNotAvailableAtPickupPoint,
                    $"The pickup point does not offer {product.Slug}.",
                    new Dictionary<string, object?> { ["productId"] = product.Id });
            }

            var max = ContractPurchaseRules.MaxItems(contract, product.Type, heldCylinders);
            var total = lines.Where(line => line.Product.Type == product.Type).Sum(line => line.Quantity);
            if (total > max)
            {
                var error = product.Type == ProductType.Refill ? ComgasErrors.RefillExceedsHeldCylinders : ComgasErrors.CylinderLimitExceeded;
                throw new ComgasException(error, $"At most {max} items of {product.Slug}.", new Dictionary<string, object?> { ["productId"] = product.Id, ["max"] = max });
            }
        }

        var accessToken = OrderAccessToken.Generate();
        var order = new Order(reservationCode, contract, pickupPoint, payer, accessToken.Hash, languageCode, termsVersion, idempotencyKey, customerUserId);
        order._lines.AddRange(lines.Select(line => new OrderLine(order.Id, line.Product, line.Quantity)));
        var pricing = OrderPricingCalculator.Calculate(order._lines, lines.First().Product.Price.CurrencyId);
        order.Subtotal = pricing.Subtotal;
        order.Total = pricing.Total;
        order.ExpectedReturnedCylindersQuantity = order._lines.Where(line => line.ProductType == ProductType.Refill).Sum(line => line.ItemsQuantity);
        order._events.Add(OrderEvent.StatusChanged(order.Id, null, OrderStatus.Placed, isVisibleToPayer: true));
        contract.PreferPickupPoint(pickupPoint.Id);
        return (order, accessToken);
    }

    public bool AcceptsAccessToken(string? token) => OrderAccessToken.Matches(token, AccessTokenHash);

    /// <summary>
    /// Enlace nuevo (ResendOrderAccessLinkCommand): el token anterior deja de valer. Devuelve el nuevo; hay que guardarlo
    /// cifrado con <see cref="KeepProtectedAccessToken"/>.
    /// </summary>
    public OrderAccessToken RotateAccessToken()
    {
        var token = OrderAccessToken.Generate();
        AccessTokenHash = token.Hash;
        AccessTokenProtected = null;
        _events.Add(OrderEvent.Create(Id, OrderEventType.AccessLinkResent, isVisibleToPayer: false));
        return token;
    }

    /// <summary>Guarda el token ya cifrado (Data Protection) para los enlaces de los correos.</summary>
    public void KeepProtectedAccessToken(string protectedToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(protectedToken);
        AccessTokenProtected = protectedToken;
    }

    /// <summary>
    /// Pagado: guarda el código de recogida (ya cifrado), fija desde cuándo se puede recoger y cuándo hacer el
    /// seguimiento, y publica PaidOrderDomainEvent. Solo desde Placed.
    /// </summary>
    public void MarkAsPaid(DateTime paidAt, string pickupCodeProtected, string verificationCode, DateTime pickupAvailableFrom, DateTime pickupFollowUpAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pickupCodeProtected);
        ArgumentException.ThrowIfNullOrWhiteSpace(verificationCode);
        EnsureStatus(OrderStatus.Placed, OrderStatus.Paid);
        Status = OrderStatus.Paid;
        PaidAt = paidAt;
        PickupCodeProtected = pickupCodeProtected;
        PickupVerificationCode = verificationCode;
        PickupAvailableFrom = pickupAvailableFrom;
        PickupFollowUpAt = pickupFollowUpAt;
        _events.Add(OrderEvent.StatusChanged(Id, OrderStatus.Placed, OrderStatus.Paid, isVisibleToPayer: true));
        AddDomainEvent(new PaidOrderDomainEvent(Id, paidAt));
    }

    /// <summary>El pago no llegó a tiempo (ExpireUnpaidOrdersCommand): Placed pasa a Cancelled. Sin reembolso: no se cobró.</summary>
    public void ExpireUnpaid(DateTime at)
    {
        EnsureStatus(OrderStatus.Placed, OrderStatus.Cancelled);
        CancelledAt = at;
        ChangeStatus(OrderStatus.Cancelled, "Payment not completed in time.", at);
    }

    /// <summary>Paid → InWarehouse: COMGAS SURL lo prepara.</summary>
    public void MoveToWarehouse(DateTime at)
    {
        EnsureStatus(OrderStatus.Paid, OrderStatus.InWarehouse);
        ChangeStatus(OrderStatus.InWarehouse, null, at);
    }

    /// <summary>InWarehouse → ReadyForPickup: ya está en el punto.</summary>
    public void MarkReadyForPickup(DateTime at)
    {
        EnsureStatus(OrderStatus.InWarehouse, OrderStatus.ReadyForPickup);
        ChangeStatus(OrderStatus.ReadyForPickup, null, at);
    }

    /// <summary>Un problema que necesita al cliente (motivo obligatorio), desde Paid, InWarehouse o ReadyForPickup.</summary>
    public void ReportIncident(string reason, DateTime at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        EnsureStatusIn(OrderStatus.Incident, OrderStatus.Paid, OrderStatus.InWarehouse, OrderStatus.ReadyForPickup);
        ChangeStatus(OrderStatus.Incident, reason.Trim(), at);
    }

    /// <summary>Cancelado por COMGAS (motivo obligatorio), antes de entregarlo. El reembolso va aparte (RefundOrderCommand).</summary>
    public void Cancel(string reason, DateTime at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        EnsureStatusIn(OrderStatus.Cancelled, OrderStatus.Placed, OrderStatus.Paid, OrderStatus.InWarehouse, OrderStatus.ReadyForPickup, OrderStatus.Incident);
        CancelledAt = at;
        ChangeStatus(OrderStatus.Cancelled, reason.Trim(), at);
    }

    /// <summary>
    /// "Sin recoger": pasaron 72 h desde que se puede recoger y no se ha entregado. Se marca una sola vez y publica
    /// NotCollectedOrderDomainEvent (correo order.not_collected al titular). Devuelve false si no toca.
    /// </summary>
    public bool MarkAsNotCollected(DateTime at)
    {
        if (NotCollectedAt is not null || PickupFollowUpAt is null || PickupFollowUpAt > at ||
            Status is not (OrderStatus.Paid or OrderStatus.InWarehouse or OrderStatus.ReadyForPickup))
        {
            return false;
        }

        NotCollectedAt = at;
        _events.Add(OrderEvent.Create(Id, OrderEventType.NotCollected, isVisibleToPayer: true));
        AddDomainEvent(new NotCollectedOrderDomainEvent(Id, at));
        return true;
    }

    private void ChangeStatus(OrderStatus to, string? note, DateTime at)
    {
        var from = Status;
        Status = to;
        _events.Add(OrderEvent.StatusChanged(Id, from, to, isVisibleToPayer: true, note: note));
        AddDomainEvent(new ChangedOrderStatusDomainEvent(Id, from, to, note, at));
    }

    private void EnsureStatusIn(OrderStatus target, params OrderStatus[] allowed)
    {
        if (!allowed.Contains(Status))
        {
            throw new ConflictException(
                ComgasErrors.OrderInvalidStatusTransition,
                $"The order cannot go from {Status} to {target}.",
                new Dictionary<string, object?> { ["from"] = Status.ToString(), ["to"] = target.ToString() });
        }
    }

    private void EnsureStatus(OrderStatus expected, OrderStatus target)
    {
        if (Status != expected)
        {
            throw new ConflictException(
                ComgasErrors.OrderInvalidStatusTransition,
                $"The order cannot go from {Status} to {target}.",
                new Dictionary<string, object?> { ["from"] = Status.ToString(), ["to"] = target.ToString() });
        }
    }

    public override void Delete() =>
        throw new ComgasException(ComgasErrorType.EntityCannotBeDeleted, "Orders are never deleted.");

    protected override IEnumerable<IEntity> GetChildEntities() => [.. _lines, .. _events];
}

/// <summary>Línea del pedido, con el nombre, el tipo y el precio del producto copiados al comprar.</summary>
public sealed class OrderLine : Entity
{
    /// <summary>Para EF Core.</summary>
    private OrderLine()
    {
        ProductName = string.Empty;
    }

    internal OrderLine(Guid orderId, Product product, int itemsQuantity)
    {
        OrderId = orderId;
        ProductId = product.Id;
        ProductName = product.Name;
        ProductSlug = product.Slug;
        ProductType = product.Type;
        UnitPriceAmount = product.Price.Amount;
        ItemsQuantity = itemsQuantity;
        LineTotalAmount = decimal.Round(product.Price.Amount * itemsQuantity, 2, MidpointRounding.AwayFromZero);
    }

    public Guid OrderId { get; private set; }

    public Guid ProductId { get; private set; }

    public string ProductName { get; private set; }

    public string ProductSlug { get; private set; } = string.Empty;

    public ProductType ProductType { get; private set; }

    public decimal UnitPriceAmount { get; private set; }

    public int ItemsQuantity { get; private set; }

    public decimal LineTotalAmount { get; private set; }
}

/// <summary>Lo que le pasa al pedido (estado, notas, entrega...). Nunca se modifica.</summary>
public sealed class OrderEvent : Entity
{
    /// <summary>Para EF Core.</summary>
    private OrderEvent()
    {
    }

    private OrderEvent(Guid orderId, OrderEventType type, OrderStatus? from, OrderStatus? to, string? note, bool isVisibleToPayer)
    {
        OrderId = orderId;
        Type = type;
        StatusFrom = from;
        StatusTo = to;
        Note = note;
        IsVisibleToPayer = isVisibleToPayer;
    }

    public Guid OrderId { get; private set; }

    public OrderEventType Type { get; private set; }

    public OrderStatus? StatusFrom { get; private set; }

    public OrderStatus? StatusTo { get; private set; }

    public string? Note { get; private set; }

    public string? EventData { get; private set; }

    public bool IsVisibleToPayer { get; private set; }

    internal static OrderEvent Create(Guid orderId, OrderEventType type, bool isVisibleToPayer, string? note = null) =>
        new(orderId, type, null, null, note, isVisibleToPayer);

    internal static OrderEvent StatusChanged(Guid orderId, OrderStatus? from, OrderStatus to, bool isVisibleToPayer, string? note = null) =>
        new(orderId, OrderEventType.StatusChanged, from, to, note, isVisibleToPayer);
}

/// <summary>Subtotal y total a partir de las líneas. No hay gastos de entrega: el titular recoge en el punto.</summary>
public static class OrderPricingCalculator
{
    public static (Money Subtotal, Money Total) Calculate(IEnumerable<OrderLine> lines, string currencyId)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var subtotal = new Money(lines.Sum(line => line.LineTotalAmount), currencyId);
        return (subtotal, subtotal);
    }
}

/// <summary>Pedido pagado: correos order.paid (con el QR) y commercial.order_paid; en F2-16, la factura.</summary>
public sealed record PaidOrderDomainEvent(Guid OrderId, DateTime OccurredAt) : BuildingBlocks.Domain.Events.DomainEvent(OccurredAt);

/// <summary>Cambio de estado: correo de estado al pagador (con copia al titular).</summary>
public sealed record ChangedOrderStatusDomainEvent(Guid OrderId, OrderStatus From, OrderStatus To, string? Note, DateTime OccurredAt)
    : BuildingBlocks.Domain.Events.DomainEvent(OccurredAt);

/// <summary>Pedido sin recoger a las 72 h: correo order.not_collected al titular (copia al pagador).</summary>
public sealed record NotCollectedOrderDomainEvent(Guid OrderId, DateTime OccurredAt) : BuildingBlocks.Domain.Events.DomainEvent(OccurredAt);

/// <summary>Reembolso registrado en la pasarela (RefundOrderCommand): emite la nota de crédito por ese importe.</summary>
public sealed record RefundedOrderDomainEvent(Guid OrderId, Money Amount, DateTime OccurredAt) : BuildingBlocks.Domain.Events.DomainEvent(OccurredAt);
