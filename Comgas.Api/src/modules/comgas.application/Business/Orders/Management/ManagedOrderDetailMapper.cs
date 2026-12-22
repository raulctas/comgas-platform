using Comgas.Domain.Contracts;
using Comgas.Domain.Orders;
using Comgas.Domain.Users;

namespace Comgas.Application.Business.Orders.Management;

/// <summary>Arma la ficha del gestor: lo que ve el pagador, los datos completos y quién hizo cada cambio.</summary>
public sealed class ManagedOrderDetailMapper(OrderDetailMapper payerMapper, IUserRepository users)
{
    public async Task<ManagedOrderDetailDto> Map(Order order, Contract contract, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(contract);
        var authorIds = order.Events.Select(item => item.CreatedBy).OfType<Guid>().Distinct().ToList();
        var names = (await users.GetByIds(authorIds, cancellationToken)).ToDictionary(user => user.Id, user => user.FullName);
        string? NameOf(Guid? userId) => userId is { } id ? names.GetValueOrDefault(id) : null;

        var detail = await payerMapper.Map(order, contract, cancellationToken);
        return new ManagedOrderDetailDto(
            detail.ReservationCode,
            detail.Status,
            detail.CreatedAt,
            detail.PaidAt,
            detail.PickupAvailableFrom,
            detail.IsNotCollected,
            detail.DeliveredAt,
            detail.CancelledAt,
            detail.Contract,
            detail.PickupPoint,
            detail.HasPickupCode,
            detail.Payer,
            detail.PickupPerson,
            detail.Lines,
            detail.Subtotal,
            detail.Total,
            detail.ExpectedReturnedCylindersQuantity,
            [.. order.Events.OrderBy(item => item.CreatedAt).Select(item => new TimelineEventDto(item.CreatedAt, item.Type.ToString(), item.StatusTo, item.Note, NameOf(item.CreatedBy)))],
            detail.CanRetryPayment,
            contract.Id,
            new ManagedOrderHolderDto(order.Holder.FullName, order.Holder.NationalId, order.Holder.Phone, order.Holder.Email, contract.Address),
            new ManagedOrderPayerDto(order.Payer.FullName, order.Payer.Email, order.Payer.Phone, order.Payer.CountryId, order.CustomerUserId),
            order.IsCollectedByHolder
                ? new ManagedOrderPickupPersonDto(order.Holder.FullName, order.Holder.NationalId, true)
                : new ManagedOrderPickupPersonDto(order.PickupFullName!, order.PickupNationalId!, false),
            order.AllowedStatuses,
            order.RowVersion);
    }
}
