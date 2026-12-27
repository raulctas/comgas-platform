using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Contracts;
using Comgas.Domain.Orders;

namespace Comgas.Application.Business.Orders.Management;

/// <summary>
/// POST ~/management/orders/{código}/status-changes: el gestor pasa el pedido a otro estado. RowVersion es la de la ficha
/// que tenía delante: si alguien lo cambió después, 409 (ConcurrentUpdate).
/// </summary>
public sealed record ChangeOrderStatusCommand : Command<ManagedOrderDetailDto>
{
    /// <summary>El de la ruta.</summary>
    [JsonIgnore]
    public string ReservationCode { get; init; } = string.Empty;

    [Required]
    public OrderStatus? TargetStatus { get; init; }

    [StringLength(500)]
    public string? Note { get; init; }

    [Required]
    public int? RowVersion { get; init; }
}

public sealed class ChangeOrderStatusCommandHandler(
    IUnitOfWork unitOfWork,
    ManagedOrderAccess orders,
    IContractRepository contracts,
    ManagedOrderDetailMapper mapper,
    IDateTimeProvider clock) : CommandHandler<ChangeOrderStatusCommand, ManagedOrderDetailDto>(unitOfWork)
{
    public override async Task<ManagedOrderDetailDto> Handle(ChangeOrderStatusCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var order = await orders.GetVersion(command.ReservationCode, command.RowVersion, cancellationToken);

        order.ChangeStatus(command.TargetStatus!.Value, command.Note, clock.UtcNow);
        await UnitOfWork.CommitAsync(cancellationToken);
        return await mapper.Map(order, await contracts.GetById(order.ContractId, cancellationToken), cancellationToken);
    }
}
