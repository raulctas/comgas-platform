using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain;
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

public sealed class VerifyPickupCodeQueryHandler(PickupCodeCheck check, IContractRepository contracts, ICylinderRepository cylinders, ManagedOrderDetailMapper mapper)
    : QueryHandler<VerifyPickupCodeQuery, PickupVerificationDto>
{
    public override async Task<PickupVerificationDto> Handle(VerifyPickupCodeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var order = await check.Find(PickupCode.ReadReservationCode(query.PickupCode) ?? query.ReservationCode, query.PickupCode, query.VerificationCode, cancellationToken);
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

        order.EnsureCanBeDelivered();
        var delivered = new Dictionary<string, (Cylinder Cylinder, decimal GrossWeight)>();
        foreach (var input in command.DeliveredCylinders)
        {
            var serialNumber = Cylinder.NormalizeSerialNumber(input.SerialNumber);
            // Uno repetido se queda en uno: faltará para llegar a la cantidad del pedido.
            delivered[serialNumber] = (await FindOrRegister(serialNumber, input, cancellationToken), input.GrossWeightKilograms!.Value);
        }

        var returnedNumbers = command.ReturnedCylinderSerialNumbers.Select(Cylinder.NormalizeSerialNumber).ToHashSet();
        var returned = (await cylinders.GetHeldBy(order.ContractId, cancellationToken)).Where(cylinder => returnedNumbers.Contains(cylinder.SerialNumber)).ToList();
        order.Deliver([.. delivered.Values], returned, clock.UtcNow);
        await UnitOfWork.CommitAsync(cancellationToken);
        return await mapper.Map(order, await contracts.GetById(order.ContractId, cancellationToken), cancellationToken);
    }

    private async Task<Cylinder> FindOrRegister(string serialNumber, DeliveredCylinderInput input, CancellationToken cancellationToken)
    {
        if (await cylinders.FindBySerialNumber(serialNumber, cancellationToken) is { } known)
        {
            return known;
        }

        if (input.TareWeightKilograms is not { } tare)
        {
            throw new ConflictException(
                ComgasErrors.CylinderTareRequired,
                "It is the first time this cylinder is used: its tare weight is needed.",
                new Dictionary<string, object?> { ["serialNumber"] = serialNumber });
        }

        var cylinder = Cylinder.Register(serialNumber, Cylinder.NominalWeightKilograms, tare);
        cylinders.Insert(cylinder);
        return cylinder;
    }
}

/// <summary>Encuentra el pedido de un código de recogida. Si no coincide, el mismo error exista o no el pedido.</summary>
public sealed class PickupCodeCheck(IOrderRepository orders, PickupCodes codes)
{
    public async Task<Order> Find(string? reservationCode, string? pickupCode, string? verificationCode, CancellationToken cancellationToken)
    {
        var order = ReservationCode.TryParse(reservationCode, out var code) ? await orders.FindByReservationCode(code, cancellationToken) : null;
        if (order?.Status == OrderStatus.Delivered)
        {
            order.EnsureCanBeDelivered();
        }

        return order is not null && codes.Find(order) is { } expected && expected.Matches(pickupCode, verificationCode)
            ? order
            : throw new ConflictException(ComgasErrors.PickupCodeMismatch, "The code is not the one of this order.");
    }
}
