using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;
using Comgas.Domain.Orders;

namespace Comgas.Application.Business.Orders.Management;

/// <summary>POST ~/management/orders/{código}/cylinder-replacements: cambia sin coste un cilindro ya entregado que ha salido mal.</summary>
public sealed record ReplaceDeliveredCylinderCommand : Command<ManagedOrderDetailDto>
{
    /// <summary>El de la ruta.</summary>
    [JsonIgnore]
    public string ReservationCode { get; init; } = string.Empty;

    /// <summary>El que devuelve el cliente: uno de ReplaceableCylinders.</summary>
    [Required]
    [StringLength(Cylinder.SerialNumberMaxLength)]
    public string ReturnedSerialNumber { get; init; } = string.Empty;

    [Required]
    public DeliveredCylinderInput DeliveredCylinder { get; init; } = new();

    [Required]
    [StringLength(500)]
    public string Reason { get; init; } = string.Empty;

    [Required]
    public int? RowVersion { get; init; }
}

public sealed class ReplaceDeliveredCylinderCommandHandler(
    IUnitOfWork unitOfWork,
    IOrderRepository orders,
    IContractRepository contracts,
    ICylinderRepository cylinders,
    CylinderRegistry registry,
    ManagedOrderDetailMapper mapper) : CommandHandler<ReplaceDeliveredCylinderCommand, ManagedOrderDetailDto>(unitOfWork)
{
    public override async Task<ManagedOrderDetailDto> Handle(ReplaceDeliveredCylinderCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var order = (ReservationCode.TryParse(command.ReservationCode, out var code) ? await orders.FindByReservationCode(code, cancellationToken) : null)
            ?? throw new NotFoundException(nameof(Order), command.ReservationCode);
        if (order.RowVersion != command.RowVersion)
        {
            throw new ConcurrentUpdateException(nameof(Order), order.ReservationCode.Value);
        }

        var returned = await cylinders.FindBySerialNumber(Cylinder.NormalizeSerialNumber(command.ReturnedSerialNumber), cancellationToken)
            ?? throw new ConflictException(ComgasErrors.CylinderNotInOrder, "The returned cylinder does not exist.");
        var delivered = await registry.FindOrRegister(command.DeliveredCylinder, cancellationToken);
        order.ReplaceCylinder(returned, delivered, command.DeliveredCylinder.GrossWeightKilograms!.Value, command.Reason);
        await UnitOfWork.CommitAsync(cancellationToken);
        return await mapper.Map(order, await contracts.GetById(order.ContractId, cancellationToken), cancellationToken);
    }
}

/// <summary>Los cilindros se dan de alta la primera vez que se entregan, con la tara grabada en ellos.</summary>
public sealed class CylinderRegistry(ICylinderRepository cylinders)
{
    public async Task<Cylinder> FindOrRegister(DeliveredCylinderInput input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        var serialNumber = Cylinder.NormalizeSerialNumber(input.SerialNumber);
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
