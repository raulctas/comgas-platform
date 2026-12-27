using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain.Contracts;
using Comgas.Domain.Orders;

namespace Comgas.Application.Business.Orders.Management;

/// <summary>
/// POST ~/management/orders/{código}/notes: una nota interna, en cualquier estado del pedido. No pide RowVersion porque
/// añadir una nota no pisa el trabajo de nadie.
/// </summary>
public sealed record AddOrderNoteCommand : Command<ManagedOrderDetailDto>
{
    /// <summary>El de la ruta.</summary>
    [JsonIgnore]
    public string ReservationCode { get; init; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string? Note { get; init; }
}

public sealed class AddOrderNoteCommandHandler(
    IUnitOfWork unitOfWork,
    ManagedOrderAccess orders,
    IContractRepository contracts,
    ManagedOrderDetailMapper mapper) : CommandHandler<AddOrderNoteCommand, ManagedOrderDetailDto>(unitOfWork)
{
    public override async Task<ManagedOrderDetailDto> Handle(AddOrderNoteCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var order = await orders.Get(command.ReservationCode, cancellationToken);

        order.AddNote(command.Note!);
        await UnitOfWork.CommitAsync(cancellationToken);
        return await mapper.Map(order, await contracts.GetById(order.ContractId, cancellationToken), cancellationToken);
    }
}
