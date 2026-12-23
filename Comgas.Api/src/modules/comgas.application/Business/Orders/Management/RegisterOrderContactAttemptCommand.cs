using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain.Contracts;
using Comgas.Domain.Orders;

namespace Comgas.Application.Business.Orders.Management;

/// <summary>
/// POST ~/management/orders/{código}/contact-attempts: un intento de hablar con el titular, en cualquier estado del pedido.
/// Como las notas, no pide RowVersion.
/// </summary>
public sealed record RegisterOrderContactAttemptCommand : Command<ManagedOrderDetailDto>
{
    /// <summary>El de la ruta.</summary>
    [JsonIgnore]
    public string ReservationCode { get; init; } = string.Empty;

    [Required]
    [EnumDataType(typeof(ContactChannel))]
    public ContactChannel? Channel { get; init; }

    [Required]
    [EnumDataType(typeof(ContactResult))]
    public ContactResult? Result { get; init; }

    [StringLength(500)]
    public string? Note { get; init; }
}

public sealed class RegisterOrderContactAttemptCommandHandler(
    IUnitOfWork unitOfWork,
    IOrderRepository orders,
    IContractRepository contracts,
    ManagedOrderDetailMapper mapper) : CommandHandler<RegisterOrderContactAttemptCommand, ManagedOrderDetailDto>(unitOfWork)
{
    public override async Task<ManagedOrderDetailDto> Handle(RegisterOrderContactAttemptCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var order = ReservationCode.TryParse(command.ReservationCode, out var code)
            ? await orders.FindByReservationCode(code, cancellationToken)
            : null;
        if (order is null)
        {
            throw new NotFoundException("Order", command.ReservationCode);
        }

        order.RegisterContactAttempt(new ContactAttempt(command.Channel!.Value, command.Result!.Value), command.Note);
        await UnitOfWork.CommitAsync(cancellationToken);
        return await mapper.Map(order, await contracts.GetById(order.ContractId, cancellationToken), cancellationToken);
    }
}
