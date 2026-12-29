using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain.Common;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;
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
    /// <summary>
    /// Los cambios que hace el gestor. Pagar, entregar, cancelar y reembolsar tienen sus propias reglas y no pasan por aquí.
    /// </summary>
    private static readonly Dictionary<OrderStatus, OrderStatus[]> ManualTransitions = new()
    {
        [OrderStatus.Paid] = [OrderStatus.InWarehouse, OrderStatus.Incident],
        [OrderStatus.InWarehouse] = [OrderStatus.ReadyForPickup, OrderStatus.Incident],
        [OrderStatus.ReadyForPickup] = [OrderStatus.Incident],
        [OrderStatus.Incident] = [OrderStatus.InWarehouse, OrderStatus.ReadyForPickup],
    };

    private readonly List<OrderLine> _lines = [];
    private readonly List<OrderEvent> _events = [];
    private readonly List<OrderDeliveryCylinder> _deliveryCylinders = [];

    /// <summary>Para EF Core.</summary>
    private Order()
    {
        ReservationCode = null!;
        Holder = null!;
        Pickup = null!;
        Payer = null!;
        AccessTokenHash = string.Empty;
        Subtotal = Money.Dollars(0);
        Total = Money.Dollars(0);
        LanguageCode = EmailLanguage.Spanish;
        TermsVersion = string.Empty;
    }

    private Order(ReservationCode reservationCode, Contract contract, PickupPoint pickupPoint, PickupPerson pickup, PickupPerson? messenger, PayerDetails payer, string accessTokenHash, string? languageCode, string termsVersion, Guid idempotencyKey, Guid? customerUserId)
    {
        ReservationCode = reservationCode;
        ContractId = contract.Id;
        Holder = new HolderSnapshot(contract.HolderFullName, contract.NationalId?.Value, contract.Phone?.Value, contract.Email, contract.MunicipalityId);
        PickupPointId = pickupPoint.Id;
        Pickup = pickup;
        MessengerContactId = messenger?.ContactId;
        MessengerFullName = messenger?.FullName;
        MessengerNationalId = messenger?.NationalId;
        MessengerPhone = messenger?.Phone;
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

    /// <summary>Cuánto espera el pago antes de cancelarse solo.</summary>
    public static readonly TimeSpan PaymentExpiresAfter = TimeSpan.FromHours(24);

    /// <summary>Listo durante más tiempo: "Sin recoger".</summary>
    public static readonly TimeSpan NotCollectedAfter = TimeSpan.FromHours(72);

    /// <summary>Pagado o en almacén durante más tiempo sin avanzar: atascado.</summary>
    public static readonly TimeSpan DelayedAfter = TimeSpan.FromHours(48);

    public ReservationCode ReservationCode { get; private set; }

    public Guid ContractId { get; private set; }

    public HolderSnapshot Holder { get; private set; }

    public Guid PickupPointId { get; private set; }

    public PayerDetails Payer { get; private set; }

    /// <summary>Si compró con la cuenta opcional.</summary>
    public Guid? CustomerUserId { get; private set; }

    /// <summary>La persona que lo recoge, tal como era al comprar.</summary>
    public PickupPerson Pickup { get; private set; }

    public Guid? MessengerContactId { get; private set; }

    public string? MessengerFullName { get; private set; }

    public string? MessengerNationalId { get; private set; }

    public string? MessengerPhone { get; private set; }

    /// <summary>
    /// Quien viene en lugar de <see cref="Pickup"/>, si no puede ir: lleva su carné y el código. null si va
    /// la propia persona. En columnas sueltas porque un tipo complejo de EF Core no puede ser null.
    /// </summary>
    public PickupPerson? Messenger =>
        MessengerFullName is null ? null : new PickupPerson(MessengerContactId, MessengerFullName, MessengerNationalId!, MessengerPhone!);

    /// <summary>Quien se espera en el punto: el mensajero, si lo hay.</summary>
    public PickupPerson ExpectedCollector => Messenger ?? Pickup;

    /// <summary>Quien se lo llevó de verdad; null hasta la entrega.</summary>
    public string? CollectorFullName { get; private set; }

    public string? CollectorNationalId { get; private set; }

    /// <summary>El nombre de quien se lo llevó o, hasta la entrega, de quien se espera.</summary>
    public string CollectedByName => CollectorFullName ?? ExpectedCollector.FullName;

    public string AccessTokenHash { get; private set; }

    public OrderStatus Status { get; private set; }

    /// <summary>Cilindros vacíos que hay que entregar al recogerlo (uno por recarga).</summary>
    public int ExpectedReturnedCylindersQuantity { get; private set; }

    public Money Subtotal { get; private set; }

    public Money Total { get; private set; }

    public string LanguageCode { get; private set; }

    public string TermsVersion { get; private set; }

    public Guid IdempotencyKey { get; private set; }

    /// <summary>De la cuenta de prueba: se paga con la pasarela simulada y se borra antes de vender. Por lo demás, cuenta como cualquier otro.</summary>
    public bool IsTest { get; private set; }

    /// <summary>Descontó sus unidades del cupo del punto: vuelven si se cancela.</summary>
    public bool HoldsQuota { get; private set; }

    public DateTime? PaidAt { get; private set; }

    /// <summary>El código de recogida, cifrado; null hasta que se paga.</summary>
    public string? ProtectedPickupCode { get; private set; }

    /// <summary>Si el código de recogida sirve ahora: desde el pago hasta la entrega.</summary>
    public bool HasPickupCode =>
        ProtectedPickupCode is not null && Status is OrderStatus.Paid or OrderStatus.InWarehouse or OrderStatus.ReadyForPickup or OrderStatus.Incident;

    public DateTime? PickupAvailableFrom { get; private set; }

    public DateTime? PickupFollowUpAt { get; private set; }

    public DateTime? NotCollectedAt { get; private set; }

    public DateTime? DeliveredAt { get; private set; }

    public DateTime? CancelledAt { get; private set; }

    public int RowVersion { get; private set; }

    public IReadOnlyList<OrderLine> Lines => _lines;

    public IReadOnlyList<OrderEvent> Events => _events;

    /// <summary>Los cilindros que han cambiado de manos al entregarlo.</summary>
    public IReadOnlyList<OrderDeliveryCylinder> DeliveryCylinders => _deliveryCylinders;

    /// <summary>Cilindros llenos que hay que entregar: los nuevos y uno por recarga.</summary>
    public int CylindersToDeliverQuantity =>
        _lines.Where(line => line.ProductType is ProductType.NewCylinderWithGas or ProductType.Refill).Sum(line => line.ItemsQuantity);

    /// <summary>A qué estados puede pasarlo ahora el gestor.</summary>
    public IReadOnlyList<OrderStatus> AllowedStatuses => ManualTransitions.GetValueOrDefault(Status, []);

    /// <summary>El equipo puede cancelarlo hasta que se entrega.</summary>
    public bool CanBeCancelled => Status is OrderStatus.Placed or OrderStatus.Paid or OrderStatus.InWarehouse or OrderStatus.ReadyForPickup or OrderStatus.Incident;

    /// <summary>Desde cuándo está en su estado, según el historial.</summary>
    public DateTime StatusSince => _events.Where(item => item.StatusTo == Status).Max(item => item.CreatedAt);

    public void MarkAsTest() => IsTest = true;

    /// <summary>Se descuenta al guardar el pedido; si no queda bastante, no se guarda (ProductSoldOut).</summary>
    public void TakeQuota(DateTime at)
    {
        HoldsQuota = true;
        AddDomainEvent(new PlacedOrderDomainEvent(Id, at));
    }

    /// <summary>
    /// Crea el pedido en Placed. Reglas: al menos una línea; misma divisa; contrato activo; punto activo, en un municipio
    /// con servicio, que ofrece todos los productos; cilindros nuevos hasta el límite del contrato; recargas como mucho
    /// tantas como cilindros tiene. Devuelve el token de acceso, que no se guarda.
    /// </summary>
    public static (Order Order, OrderAccessToken AccessToken) Place(
        ReservationCode reservationCode,
        Contract contract,
        PickupPoint pickupPoint,
        PickupPerson pickup,
        IReadOnlyCollection<(Product Product, int Quantity)> lines,
        int heldCylinders,
        PayerDetails payer,
        string? languageCode,
        string termsVersion,
        Guid idempotencyKey,
        Guid? customerUserId,
        PickupPerson? messenger = null)
    {
        ArgumentNullException.ThrowIfNull(reservationCode);
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(pickupPoint);
        ArgumentNullException.ThrowIfNull(pickup);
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

            var max = ContractPurchaseRules.MaxItems(product.Type, heldCylinders);
            var total = lines.Where(line => line.Product.Type == product.Type).Sum(line => line.Quantity);
            if (total > max)
            {
                var error = product.Type == ProductType.Refill ? ComgasErrors.RefillExceedsHeldCylinders : ComgasErrors.CylinderLimitExceeded;
                throw new ComgasException(error, $"At most {max} items of {product.Slug}.", new Dictionary<string, object?> { ["productId"] = product.Id, ["max"] = max });
            }
        }

        var accessToken = OrderAccessToken.Generate();
        var order = new Order(reservationCode, contract, pickupPoint, pickup, messenger, payer, accessToken.Hash, languageCode, termsVersion, idempotencyKey, customerUserId);
        order._lines.AddRange(lines.Select(line => new OrderLine(order.Id, line.Product, line.Quantity)));
        var pricing = OrderPricingCalculator.Calculate(order._lines, lines.First().Product.Price.CurrencyId);
        order.Subtotal = pricing.Subtotal;
        order.Total = pricing.Total;
        order.ExpectedReturnedCylindersQuantity = order._lines.Where(line => line.ProductType == ProductType.Refill).Sum(line => line.ItemsQuantity);
        order._events.Add(OrderEvent.StatusChanged(order.Id, null, OrderStatus.Placed, isVisibleToPayer: true));
        contract.Prefer(pickupPoint.Id, pickup.ContactId);
        return (order, accessToken);
    }

    /// <summary>
    /// La pasarela ha cobrado el total: el pedido pasa de Placed a Paid y se puede preparar. Desde ahora tiene código de
    /// recogida (ya cifrado) y una fecha desde la que se puede recoger.
    /// </summary>
    public void MarkAsPaid(DateTime at, DateTime pickupFrom, string protectedPickupCode, string paymentReference)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(protectedPickupCode);
        if (Status != OrderStatus.Placed)
        {
            throw new ConflictException(ComgasErrors.OrderInvalidStatusTransition, "Only placed orders can be paid.");
        }

        _events.Add(OrderEvent.StatusChanged(Id, Status, OrderStatus.Paid, isVisibleToPayer: true));
        Status = OrderStatus.Paid;
        PaidAt = at;
        PickupAvailableFrom = pickupFrom;
        ProtectedPickupCode = protectedPickupCode;
        AddDomainEvent(new PaidOrderDomainEvent(Id, paymentReference, at));
    }

    /// <summary>Cancela el pedido que nadie ha pagado a tiempo. Devuelve false si ya no espera el pago.</summary>
    public bool ExpireUnpaid(DateTime at)
    {
        if (Status != OrderStatus.Placed)
        {
            return false;
        }

        _events.Add(OrderEvent.StatusChanged(Id, Status, OrderStatus.Cancelled, isVisibleToPayer: true));
        Status = OrderStatus.Cancelled;
        CancelledAt = at;
        AddDomainEvent(new ExpiredOrderDomainEvent(Id, at));
        return true;
    }

    /// <summary>El equipo cancela el pedido, con su motivo. El dinero, si se había pagado, se devuelve aparte.</summary>
    public void Cancel(string reason, DateTime at)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ComgasException(ComgasErrors.NoteRequired, "The reason is empty.");
        }

        if (!CanBeCancelled)
        {
            throw new ConflictException(ComgasErrors.OrderInvalidStatusTransition, $"An order in {Status} cannot be cancelled.");
        }

        _events.Add(OrderEvent.StatusChanged(Id, Status, OrderStatus.Cancelled, isVisibleToPayer: true, reason.Trim()));
        Status = OrderStatus.Cancelled;
        CancelledAt = at;
        AddDomainEvent(new CancelledOrderDomainEvent(Id, PaidAt is not null, at));
    }

    /// <summary>
    /// Comprueba que se puede devolver ese importe. Devolver todo lo que queda de un pedido en marcha dejaría que alguien
    /// lo recogiera gratis: antes hay que cancelarlo.
    /// </summary>
    public void EnsureCanBeRefunded(decimal amount, decimal refundable)
    {
        if (amount <= 0 || amount > refundable)
        {
            throw new ConflictException(ComgasErrors.RefundExceedsPaidAmount, "The refund is more than what is left to refund.");
        }

        if (amount == refundable && CanBeCancelled)
        {
            throw new ConflictException(ComgasErrors.RefundNeedsCancellation, "Cancel the order before refunding all of it.");
        }
    }

    /// <summary>La pasarela ha devuelto dinero. Un pedido cancelado del que ya no queda nada por devolver pasa a Refunded.</summary>
    public void RegisterRefund(Money amount, decimal left, string reason, DateTime at)
    {
        ArgumentNullException.ThrowIfNull(amount);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        var note = $"{amount}. {reason.Trim()}";
        if (Status == OrderStatus.Cancelled && left == 0)
        {
            _events.Add(OrderEvent.StatusChanged(Id, Status, OrderStatus.Refunded, isVisibleToPayer: true, note));
            Status = OrderStatus.Refunded;
        }
        else
        {
            _events.Add(OrderEvent.Refunded(Id, note));
        }

        AddDomainEvent(new RefundedOrderDomainEvent(Id, amount.Amount, at));
    }

    /// <summary>
    /// Cambio de estado del gestor, según <see cref="AllowedStatuses"/>; si no toca, OrderInvalidStatusTransition (409). Al
    /// entrar en Incident y al salir hace falta explicar por qué (NoteRequired). Al pasar a ReadyForPickup, también tras una
    /// incidencia, se puede recoger desde ese momento (o desde más tarde, si ya estaba fijado) y las 72 horas empiezan de nuevo.
    /// </summary>
    public void ChangeStatus(OrderStatus target, string? note, DateTime at)
    {
        if (!AllowedStatuses.Contains(target))
        {
            throw new ConflictException(
                ComgasErrors.OrderInvalidStatusTransition,
                $"The order cannot go from {Status} to {target}.",
                new Dictionary<string, object?> { ["from"] = Status.ToString(), ["to"] = target.ToString() });
        }

        var reason = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (reason is null && (target == OrderStatus.Incident || Status == OrderStatus.Incident))
        {
            throw new ComgasException(ComgasErrors.NoteRequired, "Explain the incident or how it was solved.");
        }

        _events.Add(OrderEvent.StatusChanged(Id, Status, target, isVisibleToPayer: true, reason));
        Status = target;
        if (target == OrderStatus.ReadyForPickup)
        {
            // Ya está en el punto: se puede recoger, aunque no hayan pasado las 72 horas.
            PickupAvailableFrom = at;
            NotCollectedAt = null;
        }

        AddDomainEvent(new ChangedOrderStatusDomainEvent(Id, target, at));
    }

    /// <summary>
    /// Entrega el pedido en el punto. Tiene que estar listo para recoger; van tantos cilindros llenos como se compraron,
    /// ninguno con otro dueño y todos con su gas, y vuelven tantos vacíos del contrato como recargas. Los llenos pasan a
    /// ser del contrato y los vacíos, del almacén.
    /// </summary>
    public void Deliver(
        IReadOnlyCollection<(Cylinder Cylinder, decimal GrossWeightKilograms)> delivered,
        IReadOnlyCollection<Cylinder> returned,
        DateTime at,
        OrderCollector? collector = null)
    {
        ArgumentNullException.ThrowIfNull(delivered);
        ArgumentNullException.ThrowIfNull(returned);
        EnsureCanBeDelivered();
        var collectorId = collector?.NationalId.Value ?? ExpectedCollector.NationalId;
        if (Messenger is not null && collectorId != Messenger.NationalId && collectorId != Pickup.NationalId)
        {
            throw new ConflictException(ComgasErrors.CollectorNotAuthorized, "The order has a messenger: only they or the final customer can collect it.");
        }

        if (returned.Count != ExpectedReturnedCylindersQuantity || returned.Any(cylinder => cylinder.ContractId != ContractId))
        {
            throw new ConflictException(ComgasErrors.ReturnedCylinderMismatch, "The empty cylinders are not the ones this contract has to return.");
        }

        if (delivered.Count != CylindersToDeliverQuantity)
        {
            throw new ConflictException(ComgasErrors.DeliveredCylinderMismatch, $"{CylindersToDeliverQuantity} cylinders have to be delivered.");
        }

        foreach (var (cylinder, grossWeight) in delivered)
        {
            HandOver(cylinder, grossWeight, DeliveryCylinderDirection.Delivered);
        }

        foreach (var cylinder in returned)
        {
            TakeBack(cylinder, DeliveryCylinderDirection.Returned);
        }

        CollectorNationalId = collectorId;
        CollectorFullName = collectorId == Pickup.NationalId ? Pickup.FullName : Messenger?.FullName ?? collector!.FullName;
        _events.Add(OrderEvent.StatusChanged(Id, Status, OrderStatus.Delivered, isVisibleToPayer: true, DescribeDelivery()));
        Status = OrderStatus.Delivered;
        DeliveredAt = at;
        AddDomainEvent(new DeliveredOrderDomainEvent(Id, at));
    }

    /// <summary>
    /// Cambia sin coste un cilindro de este pedido que ha salido mal por otro lleno. El que vuelve tiene que seguir en
    /// poder del contrato. No mueve dinero ni cambia el estado; queda en el historial del equipo con su motivo.
    /// </summary>
    public void ReplaceCylinder(Cylinder returned, Cylinder delivered, decimal grossWeightKilograms, string reason)
    {
        ArgumentNullException.ThrowIfNull(returned);
        ArgumentNullException.ThrowIfNull(delivered);
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ComgasException(ComgasErrors.NoteRequired, "The reason is empty.");
        }

        if (GetReplaceable([returned]).Count == 0)
        {
            throw new ConflictException(ComgasErrors.CylinderNotInOrder, "The contract does not hold that cylinder from this order.");
        }

        HandOver(delivered, grossWeightKilograms, DeliveryCylinderDirection.ReplacementDelivered);
        TakeBack(returned, DeliveryCylinderDirection.ReplacementReturned);
        _events.Add(OrderEvent.CylinderReplaced(Id, $"{returned.SerialNumber} por {delivered.SerialNumber}. {reason.Trim()}"));
    }

    /// <summary>De esos cilindros, los que se entregaron con este pedido y siguen en poder del contrato.</summary>
    public IReadOnlyList<Cylinder> GetReplaceable(IEnumerable<Cylinder> cylinders)
    {
        // Uno ya cambiado puede volver a entregarse, reparado: cuenta si salió más veces de las que volvió.
        int Balance(Cylinder cylinder) => _deliveryCylinders.Where(item => item.CylinderId == cylinder.Id)
            .Sum(item => item.Direction is DeliveryCylinderDirection.Delivered or DeliveryCylinderDirection.ReplacementDelivered ? 1 : -1);
        return [.. cylinders.Where(cylinder => cylinder.ContractId == ContractId && Balance(cylinder) > 0)];
    }

    /// <summary>Un cilindro lleno pasa a ser del contrato: no puede ser de nadie y lleva todo su gas.</summary>
    private void HandOver(Cylinder cylinder, decimal grossWeightKilograms, DeliveryCylinderDirection direction)
    {
        var serialNumber = new Dictionary<string, object?> { ["serialNumber"] = cylinder.SerialNumber };
        if (cylinder.ContractId is not null)
        {
            throw new ConflictException(ComgasErrors.CylinderHeldByAnotherContract, "The cylinder already belongs to a contract.", serialNumber);
        }

        if (!cylinder.IsFull(grossWeightKilograms))
        {
            throw new ConflictException(ComgasErrors.CylinderUnderweight, "The cylinder does not have all its gas.", serialNumber);
        }

        cylinder.AssignTo(ContractId, Id);
        _deliveryCylinders.Add(new OrderDeliveryCylinder(Id, cylinder, direction, grossWeightKilograms));
    }

    /// <summary>Un cilindro del contrato vuelve al almacén.</summary>
    private void TakeBack(Cylinder cylinder, DeliveryCylinderDirection direction)
    {
        cylinder.ReturnFrom(ContractId);
        _deliveryCylinders.Add(new OrderDeliveryCylinder(Id, cylinder, direction, null));
    }

    /// <summary>
    /// Solo se entrega un pedido listo para recoger, y una vez. No hace falta que hayan pasado 24 horas del pago.
    /// </summary>
    public void EnsureCanBeDelivered()
    {
        if (Status == OrderStatus.Delivered)
        {
            throw new ConflictException(ComgasErrors.OrderAlreadyDelivered, "The order was already delivered.");
        }

        if (Status != OrderStatus.ReadyForPickup)
        {
            throw new ConflictException(ComgasErrors.PickupNotYetAvailable, "The order is not ready for pickup.");
        }
    }

    /// <summary>Para el historial del equipo: quién lo recogió y qué cilindros cambiaron de manos.</summary>
    private string DescribeCollector()
    {
        if (CollectorNationalId == Pickup.NationalId)
        {
            return Pickup.FullName;
        }

        return Messenger is null
            ? $"{CollectorFullName} (carné {CollectorNationalId}, sin figurar en el pedido), con el carné de {Pickup.FullName}"
            : $"{CollectorFullName}, mensajero de {Pickup.FullName}";
    }

    private string DescribeDelivery()
    {
        string List(DeliveryCylinderDirection direction) =>
            string.Join(", ", _deliveryCylinders.Where(item => item.Direction == direction).Select(item => item.SerialNumber));
        var delivered = List(DeliveryCylinderDirection.Delivered);
        var returned = List(DeliveryCylinderDirection.Returned);
        return $"Lo recogió {DescribeCollector()}."
            + (delivered.Length > 0 ? $" Cilindros entregados: {delivered}." : string.Empty)
            + (returned.Length > 0 ? $" Vacíos recibidos: {returned}." : string.Empty);
    }

    /// <summary>Si lleva demasiado tiempo pagado o en almacén.</summary>
    public static bool IsDelayed(OrderStatus status, DateTime since, DateTime now) =>
        status is OrderStatus.Paid or OrderStatus.InWarehouse && since < now - DelayedAfter;

    /// <summary>Marca "Sin recoger" el pedido que lleva más de 72 horas listo. Devuelve false si no toca o ya lo estaba.</summary>
    public bool MarkAsNotCollected(DateTime at)
    {
        if (Status != OrderStatus.ReadyForPickup || NotCollectedAt is not null || !(PickupAvailableFrom <= at - NotCollectedAfter))
        {
            return false;
        }

        NotCollectedAt = at;
        _events.Add(OrderEvent.NotCollected(Id));
        AddDomainEvent(new NotCollectedOrderDomainEvent(Id, at));
        return true;
    }

    /// <summary>Apunta un intento de hablar con quien recoge, sin cambiar el pedido. Solo lo ve el equipo de COMGAS.</summary>
    public void RegisterContactAttempt(ContactAttempt attempt, string? note)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        _events.Add(OrderEvent.Contact(Id, attempt, string.IsNullOrWhiteSpace(note) ? null : note.Trim()));
    }

    /// <summary>Apunta algo sobre el pedido sin cambiarlo. Solo lo ve el equipo de COMGAS.</summary>
    public void AddNote(string note)
    {
        if (string.IsNullOrWhiteSpace(note))
        {
            throw new ComgasException(ComgasErrors.NoteRequired, "The note is empty.");
        }

        _events.Add(OrderEvent.InternalNote(Id, note.Trim()));
    }

    public bool AcceptsAccessToken(string? token) => OrderAccessToken.Matches(token, AccessTokenHash);

    public override void Delete() =>
        throw new ComgasException(ComgasErrorType.EntityCannotBeDeleted, "Orders are never deleted.");
}

/// <summary>Línea del pedido, con el nombre, el tipo y el precio del producto copiados al comprar.</summary>
public sealed class OrderLine : Entity
{
    /// <summary>Para EF Core.</summary>
    private OrderLine()
    {
        ProductName = string.Empty;
        ProductNameEnglish = string.Empty;
    }

    internal OrderLine(Guid orderId, Product product, int itemsQuantity)
    {
        OrderId = orderId;
        ProductId = product.Id;
        ProductName = product.Texts.Name;
        ProductNameEnglish = product.Texts.NameEnglish;
        ProductSlug = product.Slug;
        ProductType = product.Type;
        UnitPriceAmount = product.Price.Amount;
        ItemsQuantity = itemsQuantity;
        LineTotalAmount = decimal.Round(product.Price.Amount * itemsQuantity, 2, MidpointRounding.AwayFromZero);
    }

    public Guid OrderId { get; private set; }

    public Guid ProductId { get; private set; }

    public string ProductName { get; private set; }

    public string ProductNameEnglish { get; private set; }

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

    public const int NoteMaxLength = 1000;

    internal static OrderEvent StatusChanged(Guid orderId, OrderStatus? from, OrderStatus to, bool isVisibleToPayer, string? note = null) =>
        new(orderId, OrderEventType.StatusChanged, from, to, note, isVisibleToPayer);

    internal static OrderEvent InternalNote(Guid orderId, string note) =>
        new(orderId, OrderEventType.Note, null, null, note, isVisibleToPayer: false);

    internal static OrderEvent Refunded(Guid orderId, string note) =>
        new(orderId, OrderEventType.Refund, null, null, note, isVisibleToPayer: false);

    internal static OrderEvent CylinderReplaced(Guid orderId, string note) =>
        new(orderId, OrderEventType.CylinderReplaced, null, null, note, isVisibleToPayer: false);

    internal static OrderEvent NotCollected(Guid orderId) =>
        new(orderId, OrderEventType.NotCollected, null, null, null, isVisibleToPayer: false);

    internal static OrderEvent Contact(Guid orderId, ContactAttempt attempt, string? note) =>
        new(orderId, OrderEventType.ContactAttempt, null, null, note, isVisibleToPayer: false) { EventData = attempt.ToEventData() };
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
