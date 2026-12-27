using System.Globalization;
using Comgas.Application.Business.Orders;
using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;
using Comgas.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Infrastructure.Persistence.Seed;

/// <summary>
/// Pedidos de ejemplo para probar el panel mientras no hay pago (comgas.host create-sample-orders y
/// delete-sample-orders): uno o más en cada estado, con sus contratos, fechas e historial. Nunca en producción.
/// Se reconocen por su clave de idempotencia fija, así que se borran sin tocar nada más. Como el dominio todavía no tiene
/// los cambios de estado, el estado y las fechas se escriben directamente.
/// También borra los pedidos de la cuenta de prueba (delete-test-orders), esos sí en producción.
/// </summary>
public sealed class SampleOrders(
    ComgasDbContext context,
    IContractRepository contracts,
    ContractNumberGenerator numbers,
    IProductRepository products,
    IPickupPointRepository pickupPoints,
    IUserRepository users,
    PickupCodes pickupCodes,
    IDateTimeProvider clock)
{
    public const string ProductionDatabase = "comgas_production";

    private const string TermsVersion = "ejemplo";
    private const string CylinderPrefix = "EJEMPLO-";
    private const string NewCylinder = "cilindro-nuevo-10kg";
    private const string Refill = "recarga-10kg";
    private const string Module = "modulo-instalacion";

    private static readonly (string Holder, string NationalId, string PickupPointCode, int Province, int Municipality)[] Holders =
    [
        ("María Pérez García", "85010112345", "CFG-CRU", 6, 4),
        ("Yamila Rodríguez López", "90020223456", "CFG-ABR", 6, 1),
        ("Alberto Díaz Martínez", "75030334567", "HAB-BOY", 3, 2),
        ("Rosa Gómez Pérez", "68040445678", "CFG-ROD", 6, 8),
        ("Ernesto Suárez Vega", "79050556789", "CFG-LAJ", 6, 6),
    ];

    private static readonly Sample[] Samples =
    [
        new(0, OrderStatus.Placed, 0.1, NewCylinder, 1),
        new(1, OrderStatus.Placed, 0.5, Refill, 2),
        new(2, OrderStatus.Paid, 0.9, Refill, 1),
        new(3, OrderStatus.InWarehouse, 1.5, NewCylinder, 2),
        new(4, OrderStatus.ReadyForPickup, 2, Refill, 1),
        new(0, OrderStatus.ReadyForPickup, 2.5, Module, 1),
        new(1, OrderStatus.ReadyForPickup, 6, NewCylinder, 1, IsNotCollected: true),
        new(2, OrderStatus.ReadyForPickup, 8, Refill, 2, IsNotCollected: true, Contact: new(ContactChannel.Phone, ContactResult.NoAnswer)),
        new(3, OrderStatus.Incident, 3, NewCylinder, 1),
        new(4, OrderStatus.Delivered, 9, NewCylinder, 1),
        new(0, OrderStatus.Delivered, 12, Refill, 1),
        new(1, OrderStatus.Cancelled, 5, Module, 1),
        new(2, OrderStatus.Refunded, 10, NewCylinder, 1),
        // Atascados, y uno que el worker marca «Sin recoger».
        new(3, OrderStatus.Paid, 3.5, Refill, 1),
        new(4, OrderStatus.InWarehouse, 4, Module, 1),
        new(0, OrderStatus.ReadyForPickup, 4.5, Refill, 1),
    ];

    /// <summary>Los dos pedidos del cliente que se indique, sobre su propio contrato; los recoge la primera persona de ejemplo.</summary>
    private static readonly Sample[] CustomerSamples =
    [
        new(0, OrderStatus.Placed, 0.05, NewCylinder, 1),
        new(0, OrderStatus.ReadyForPickup, 2.2, Module, 1),
    ];

    private static readonly Guid[] OrderKeys = [.. Enumerable.Range(1, Samples.Length + CustomerSamples.Length).Select(index => Key(1, index))];
    private static readonly Guid[] ContractKeys = [.. Enumerable.Range(1, Holders.Length).Select(index => Key(2, index))];

    /// <summary>Crea los pedidos de ejemplo (si ya estaban, los sustituye) y devuelve cuántos.</summary>
    public async Task<int> CreateAsync(string? customerEmail, CancellationToken cancellationToken)
    {
        EnsureNotProduction();
        var own = string.IsNullOrWhiteSpace(customerEmail) ? null : await CustomerContract(customerEmail, cancellationToken);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await Remove(cancellationToken);
        var held = new List<Contract>();
        for (var index = 0; index < Holders.Length; index++)
        {
            held.Add(await SampleContract(index, cancellationToken));
        }

        for (var index = 0; index < Samples.Length; index++)
        {
            var point = await pickupPoints.FindByCode(Holders[Samples[index].Contract].PickupPointCode, cancellationToken);
            await Place(Samples[index], OrderKeys[index], held[Samples[index].Contract], point!, null, cancellationToken);
        }

        var created = Samples.Length;
        if (own is not null)
        {
            var point = await pickupPoints.FindByCode(Holders[0].PickupPointCode, cancellationToken);
            foreach (var sample in CustomerSamples)
            {
                await Place(sample, OrderKeys[created], own, point!, own.OwnerUserId, cancellationToken);
                created++;
            }
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return created;
    }

    /// <summary>Borra los pedidos de ejemplo y sus contratos, y devuelve cuántos pedidos eran.</summary>
    public async Task<int> DeleteAsync(CancellationToken cancellationToken)
    {
        EnsureNotProduction();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var deleted = await Remove(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return deleted;
    }

    /// <summary>
    /// Borra los pedidos de la cuenta de prueba, con sus pagos y los cilindros que se entregaron en ellos, y devuelve
    /// cuántos eran. La cuenta, su contrato y sus personas se quedan.
    /// </summary>
    public async Task<int> DeleteTestOrdersAsync(CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var deleted = await RemoveOrders(context.Set<Order>().IgnoreQueryFilters().Where(order => order.IsTest), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return deleted;
    }

    private static string HolderPhone(int index) => string.Create(CultureInfo.InvariantCulture, $"+5355000{index + 1:D3}");

    private static Guid Key(int kind, int index) =>
        new(string.Create(CultureInfo.InvariantCulture, $"5a3b1e00-{kind:D4}-4000-8000-{index:D12}"));

    private void EnsureNotProduction()
    {
        if (string.Equals(context.Database.GetDbConnection().Database, ProductionDatabase, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Sample orders are never created or deleted in production.");
        }
    }

    /// <summary>El contrato activo del cliente. Sin seguimiento: los pedidos de ejemplo no lo cambian.</summary>
    private async Task<Contract> CustomerContract(string email, CancellationToken cancellationToken)
    {
        var customer = await users.FindByEmail(User.NormalizeEmail(email), cancellationToken);
        var contract = customer is null
            ? null
            : await context.Set<Contract>().AsNoTracking()
                .Where(item => item.OwnerUserId == customer.Id && item.Status == ContractStatus.Active)
                .FirstOrDefaultAsync(cancellationToken);
        return contract ?? throw new InvalidOperationException("There is no customer with that email and an active contract.");
    }

    /// <summary>Un contrato de ejemplo se conserva si alguien ha hecho con él un pedido de verdad.</summary>
    private async Task<int> Remove(CancellationToken cancellationToken)
    {
        var deleted = await RemoveOrders(context.Set<Order>().IgnoreQueryFilters().Where(order => OrderKeys.Contains(order.IdempotencyKey)), cancellationToken);
        await context.Set<Cylinder>().IgnoreQueryFilters()
            .Where(cylinder => cylinder.SerialNumber.StartsWith(CylinderPrefix)
                && !context.Set<OrderDeliveryCylinder>().IgnoreQueryFilters().Any(item => item.CylinderId == cylinder.Id))
            .ExecuteDeleteAsync(cancellationToken);
        await context.Set<Contract>().IgnoreQueryFilters()
            .Where(contract => ContractKeys.Contains(contract.IdempotencyKey)
                && !context.Set<Order>().IgnoreQueryFilters().Any(order => order.ContractId == contract.Id)
                && !context.Set<Cylinder>().IgnoreQueryFilters().Any(cylinder => cylinder.ContractId == contract.Id))
            .ExecuteDeleteAsync(cancellationToken);
        return deleted;
    }

    /// <summary>Los pedidos con todo lo suyo. Se conservan los cilindros que han pasado por otro pedido.</summary>
    private async Task<int> RemoveOrders(IQueryable<Order> orders, CancellationToken cancellationToken)
    {
        var orderIds = await orders.Select(order => order.Id).ToListAsync(cancellationToken);
        await context.Set<OrderEvent>().IgnoreQueryFilters().Where(item => orderIds.Contains(item.OrderId)).ExecuteDeleteAsync(cancellationToken);
        await context.Set<OrderLine>().IgnoreQueryFilters().Where(line => orderIds.Contains(line.OrderId)).ExecuteDeleteAsync(cancellationToken);
        // Primero las devoluciones, que apuntan a su cobro.
        var payments = context.Set<Payment>().IgnoreQueryFilters().Where(payment => orderIds.Contains(payment.OrderId));
        await payments.Where(payment => payment.RefundedPaymentId != null).ExecuteDeleteAsync(cancellationToken);
        await payments.ExecuteDeleteAsync(cancellationToken);
        await RemoveCylinders(orderIds, cancellationToken);
        await orders.Where(order => orderIds.Contains(order.Id)).ExecuteDeleteAsync(cancellationToken);
        return orderIds.Count;
    }

    /// <summary>Los que se entregaron con esos pedidos, salvo los que ya han pasado por un pedido de verdad.</summary>
    private async Task RemoveCylinders(List<Guid> orderIds, CancellationToken cancellationToken)
    {
        var deliveries = context.Set<OrderDeliveryCylinder>().IgnoreQueryFilters();
        await deliveries.Where(item => orderIds.Contains(item.OrderId)).ExecuteDeleteAsync(cancellationToken);
        var cylinders = context.Set<Cylinder>().IgnoreQueryFilters();
        await cylinders
            .Where(cylinder => orderIds.Contains(cylinder.LastOrderId!.Value)
                && !deliveries.Any(item => item.CylinderId == cylinder.Id))
            .ExecuteDeleteAsync(cancellationToken);
        await cylinders.Where(cylinder => orderIds.Contains(cylinder.LastOrderId!.Value))
            .ExecuteUpdateAsync(update => update.SetProperty(cylinder => cylinder.LastOrderId, (Guid?)null), cancellationToken);
    }

    private async Task<Contract> SampleContract(int index, CancellationToken cancellationToken)
    {
        if (await contracts.FindByIdempotencyKey(ContractKeys[index], cancellationToken) is { } existing)
        {
            return existing;
        }

        var (holder, nationalId, _, province, municipality) = Holders[index];
        var now = clock.UtcNow;
        var details = new ContractDetails(
            holder,
            new NationalId(nationalId),
            new PhoneNumber(HolderPhone(index)),
            string.Create(CultureInfo.InvariantCulture, $"ejemplo{index + 1}@example.com"),
            CubaDivision.MunicipalityId(province, municipality),
            "Dirección de ejemplo",
            "es");
        var contract = Contract.Create(await numbers.Next(now.Year, cancellationToken), details, true, TermsVersion, now, ContractKeys[index]);
        contract.ClearDomainEvents();
        ((IAuditableEntity)contract).MarkCreated(now, null);
        contracts.Insert(contract);
        return contract;
    }

    private async Task Place(Sample sample, Guid key, Contract contract, PickupPoint point, Guid? customerUserId, CancellationToken cancellationToken)
    {
        var product = await products.FindBySlug(sample.Slug, cancellationToken);
        var payer = new PayerDetails("Ana Pagadora", "ana@example.com", "+34600000000", "ES");
        var heldCylinders = sample.Slug == Refill ? sample.Quantity : 0;
        var (holder, nationalId, _, _, _) = Holders[sample.Contract];
        var pickup = new PickupPerson(null, holder, nationalId, HolderPhone(sample.Contract));
        var (order, _) = Order.Place(ReservationCode.Generate(), contract, point, pickup, [(product!, sample.Quantity)], heldCylinders, payer, "es", TermsVersion, key, customerUserId);

        // Los vacíos que tendrá que traer al recoger las recargas.
        var emptyCylinders = IsClosed(sample.Status) ? 0 : order.ExpectedReturnedCylindersQuantity;
        for (var index = 0; index < emptyCylinders; index++)
        {
            var cylinder = Cylinder.Register(CylinderPrefix + ReservationCode.RandomString(5), Cylinder.NominalWeightKilograms, 12.5m);
            cylinder.AssignTo(contract.Id, null);
            context.Add(cylinder);
        }

        var placedAt = clock.UtcNow.AddDays(-sample.DaysAgo);
        foreach (var entity in order.Lines.Cast<IAuditableEntity>().Concat(order.Events).Append(order))
        {
            entity.MarkCreated(placedAt, null);
        }

        var entry = context.Add(order);
        void Set(string property, object value) => entry.Property(property).CurrentValue = value;
        var previous = OrderStatus.Placed;
        foreach (var (status, hours, date) in StepsTo(sample.Status))
        {
            var at = placedAt.AddHours(hours);
            Set(nameof(Order.Status), status);
            if (date is not null)
            {
                Set(date, at);
            }

            AddEvent(order.Id, OrderEventType.StatusChanged, previous, status, null, at);
            previous = status;
        }

        if (order.PaidAt is not null)
        {
            Set(nameof(Order.ProtectedPickupCode), pickupCodes.Issue(order.ReservationCode));
            if (order.PickupAvailableFrom is null)
            {
                Set(nameof(Order.PickupAvailableFrom), placedAt + PickupWindow.PreparationTime);
            }
        }

        if (sample.IsNotCollected)
        {
            var at = placedAt.AddHours(24 + 72);
            Set(nameof(Order.NotCollectedAt), at);
            AddEvent(order.Id, OrderEventType.NotCollected, null, null, null, at);
        }

        if (sample.Contact is not null)
        {
            AddEvent(order.Id, OrderEventType.ContactAttempt, null, null, null, placedAt.AddHours(24 + 80), sample.Contact.ToEventData());
        }
    }

    private static bool IsClosed(OrderStatus status) => status is OrderStatus.Delivered or OrderStatus.Cancelled or OrderStatus.Refunded;

    /// <summary>Por qué estados pasa el pedido después de Placed, a cuántas horas de hacerlo y qué fecha rellena cada uno.</summary>
    private static (OrderStatus Status, double Hours, string? Date)[] StepsTo(OrderStatus status)
    {
        (OrderStatus, double, string?) paid = (OrderStatus.Paid, 0.2, nameof(Order.PaidAt));
        (OrderStatus, double, string?) inWarehouse = (OrderStatus.InWarehouse, 12, null);
        (OrderStatus, double, string?) ready = (OrderStatus.ReadyForPickup, 24, nameof(Order.PickupAvailableFrom));
        return status switch
        {
            OrderStatus.Paid => [paid],
            OrderStatus.InWarehouse => [paid, inWarehouse],
            OrderStatus.ReadyForPickup => [paid, inWarehouse, ready],
            OrderStatus.Incident => [paid, inWarehouse, (OrderStatus.Incident, 20, null)],
            OrderStatus.Delivered => [paid, inWarehouse, ready, (OrderStatus.Delivered, 48, nameof(Order.DeliveredAt))],
            OrderStatus.Cancelled => [(OrderStatus.Cancelled, 24, nameof(Order.CancelledAt))],
            OrderStatus.Refunded => [paid, (OrderStatus.Refunded, 30, null)],
            _ => [],
        };
    }

    private void AddEvent(Guid orderId, OrderEventType type, OrderStatus? from, OrderStatus? to, string? note, DateTime at, string? eventData = null)
    {
        var item = (OrderEvent)Activator.CreateInstance(typeof(OrderEvent), nonPublic: true)!;
        ((IAuditableEntity)item).MarkCreated(at, null);
        var entry = context.Entry(item);
        entry.Property(value => value.OrderId).CurrentValue = orderId;
        entry.Property(value => value.Type).CurrentValue = type;
        entry.Property(value => value.StatusFrom).CurrentValue = from;
        entry.Property(value => value.StatusTo).CurrentValue = to;
        entry.Property(value => value.Note).CurrentValue = note;
        entry.Property(value => value.EventData).CurrentValue = eventData;
        entry.Property(value => value.IsVisibleToPayer).CurrentValue = type == OrderEventType.StatusChanged;
        entry.State = EntityState.Added;
    }

    private sealed record Sample(int Contract, OrderStatus Status, double DaysAgo, string Slug, int Quantity, bool IsNotCollected = false, ContactAttempt? Contact = null);
}
