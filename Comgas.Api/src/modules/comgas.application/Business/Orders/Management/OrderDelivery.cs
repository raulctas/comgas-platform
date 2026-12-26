using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Comgas.Application.Business.Contracts;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain;
using Comgas.Domain.Contacts;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;
using Comgas.Domain.Orders;

namespace Comgas.Application.Business.Orders.Management;

/// <summary>Un pedido cuyo código se ha comprobado, con lo que hace falta para entregarlo.</summary>
/// <param name="Order">La ficha: quién lo recoge, con su carné, y qué lleva.</param>
/// <param name="CylindersToDeliverQuantity">Cilindros llenos que hay que entregar.</param>
/// <param name="HeldCylinders">Números de los cilindros del contrato, para marcar los vacíos que trae.</param>
public sealed record PickupVerificationDto(ManagedOrderDetailDto Order, int CylindersToDeliverQuantity, IReadOnlyList<string> HeldCylinders);

/// <summary>POST ~/management/pickup-codes/verifications: comprueba lo leído del QR, o el código del pedido y el corto. No cambia nada.</summary>
public sealed record VerifyPickupCodeQuery(
    [StringLength(80)] string? PickupCode,
    [StringLength(20)] string? ReservationCode,
    [StringLength(20)] string? VerificationCode) : Query<PickupVerificationDto>;

public sealed class VerifyPickupCodeQueryHandler(
    PickupCodeCheck check,
    IContractRepository contracts,
    ICylinderRepository cylinders,
    ManagedOrderDetailMapper mapper,
    IDateTimeProvider clock) : QueryHandler<VerifyPickupCodeQuery, PickupVerificationDto>
{
    public override async Task<PickupVerificationDto> Handle(VerifyPickupCodeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var order = await check.Find(PickupCode.ReadReservationCode(query.PickupCode) ?? query.ReservationCode, query.PickupCode, query.VerificationCode, cancellationToken);
        if (order.Status == OrderStatus.ReadyForPickup)
        {
            // Si aún no han pasado 24 horas del pago, se dice antes de pesar nada. Los demás estados los explica la pantalla.
            order.EnsureCanBeDelivered(clock.UtcNow);
        }

        var held = await cylinders.GetHeldBy(order.ContractId, cancellationToken);
        return new PickupVerificationDto(
            await mapper.Map(order, await contracts.GetById(order.ContractId, cancellationToken), cancellationToken),
            order.CylindersToDeliverQuantity,
            [.. held.Select(cylinder => cylinder.SerialNumber)]);
    }
}

/// <summary>Un cilindro lleno que se entrega: su número, lo que marca la báscula y, la primera vez que se usa, la tara grabada en él.</summary>
public sealed record DeliveredCylinderInput
{
    [Required]
    [StringLength(Cylinder.SerialNumberMaxLength)]
    public string SerialNumber { get; init; } = string.Empty;

    [Required]
    [Range(5, 40)]
    public decimal? GrossWeightKilograms { get; init; }

    [Range(5, 30)]
    public decimal? TareWeightKilograms { get; init; }
}

/// <summary>Quien se lleva el pedido, con el carné que enseña.</summary>
public sealed record OrderCollectorInput
{
    [Required]
    [StringLength(Contact.FullNameMaxLength, MinimumLength = Contact.FullNameMinLength)]
    public string? FullName { get; init; }

    [Required]
    [RegularExpression("^[0-9]{11}$")]
    public string? NationalId { get; init; }
}

/// <summary>POST ~/management/orders/{código}/deliveries: entrega el pedido a quien presenta su código.</summary>
public sealed record RegisterOrderDeliveryCommand : Command<ManagedOrderDetailDto>
{
    /// <summary>El de la ruta.</summary>
    [JsonIgnore]
    public string ReservationCode { get; init; } = string.Empty;

    [StringLength(80)]
    public string? PickupCode { get; init; }

    [StringLength(20)]
    public string? VerificationCode { get; init; }

    /// <summary>Quién ha venido. Sin él, la persona que se esperaba: el mensajero o, si no hay, el cliente final.</summary>
    public OrderCollectorInput? Collector { get; init; }

    [Required]
    [MaxLength(200)]
    public IReadOnlyList<DeliveredCylinderInput> DeliveredCylinders { get; init; } = [];

    [Required]
    [MaxLength(200)]
    public IReadOnlyList<string> ReturnedCylinderSerialNumbers { get; init; } = [];

    /// <summary>Se ha comprobado el carné y, delante de quien recoge, el peso, el sello y la válvula.</summary>
    [AllowedValues(true)]
    public bool ChecksConfirmed { get; init; }

    [Required]
    public int? RowVersion { get; init; }
}

public sealed class RegisterOrderDeliveryCommandHandler(
    IUnitOfWork unitOfWork,
    PickupCodeCheck check,
    IContractRepository contracts,
    ICylinderRepository cylinders,
    CylinderRegistry registry,
    ManagedOrderDetailMapper mapper,
    IDateTimeProvider clock) : CommandHandler<RegisterOrderDeliveryCommand, ManagedOrderDetailDto>(unitOfWork)
{
    public override async Task<ManagedOrderDetailDto> Handle(RegisterOrderDeliveryCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var order = await check.Find(command.ReservationCode, command.PickupCode, command.VerificationCode, cancellationToken);
        if (order.RowVersion != command.RowVersion)
        {
            throw new ConcurrentUpdateException(nameof(Order), order.ReservationCode.Value);
        }

        order.EnsureCanBeDelivered(clock.UtcNow);
        var delivered = new Dictionary<string, (Cylinder Cylinder, decimal GrossWeight)>();
        foreach (var input in command.DeliveredCylinders)
        {
            // Uno repetido se queda en uno: faltará para llegar a la cantidad del pedido.
            delivered[Cylinder.NormalizeSerialNumber(input.SerialNumber)] = (await registry.FindOrRegister(input, cancellationToken), input.GrossWeightKilograms!.Value);
        }

        var returnedNumbers = command.ReturnedCylinderSerialNumbers.Select(Cylinder.NormalizeSerialNumber).ToHashSet();
        var returned = (await cylinders.GetHeldBy(order.ContractId, cancellationToken)).Where(cylinder => returnedNumbers.Contains(cylinder.SerialNumber)).ToList();
        var collector = command.Collector is { } person ? new OrderCollector(person.FullName!.Trim(), ContractInput.NationalIdFrom(person.NationalId!)) : null;
        order.Deliver([.. delivered.Values], returned, clock.UtcNow, collector);
        await UnitOfWork.CommitAsync(cancellationToken);
        return await mapper.Map(order, await contracts.GetById(order.ContractId, cancellationToken), cancellationToken);
    }
}

/// <summary>Encuentra el pedido de un código de recogida. Si no coincide, el mismo error exista o no el pedido.</summary>
public sealed class PickupCodeCheck(IOrderRepository orders, PickupCodes codes, IDateTimeProvider clock)
{
    public async Task<Order> Find(string? reservationCode, string? pickupCode, string? verificationCode, CancellationToken cancellationToken)
    {
        var order = ReservationCode.TryParse(reservationCode, out var code) ? await orders.FindByReservationCode(code, cancellationToken) : null;
        if (order?.Status == OrderStatus.Delivered)
        {
            order.EnsureCanBeDelivered(clock.UtcNow);
        }

        return order is not null && codes.Find(order) is { } expected && expected.Matches(pickupCode, verificationCode)
            ? order
            : throw new ConflictException(ComgasErrors.PickupCodeMismatch, "The code is not the one of this order.");
    }
}
