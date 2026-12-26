using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;
using Comgas.Domain.Orders;
using Comgas.Domain.Users;

namespace Comgas.Application.Business.Orders.Management;

/// <summary>Arma la ficha del gestor: lo que ve el pagador, los datos completos y quién hizo cada cambio.</summary>
public sealed class ManagedOrderDetailMapper(OrderDetailMapper payerMapper, IUserRepository users, ICylinderRepository cylinders, IDateTimeProvider clock)
{
    public async Task<ManagedOrderDetailDto> Map(Order order, Contract contract, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(contract);
        var authorIds = order.Events.Select(item => item.CreatedBy).OfType<Guid>().Distinct().ToList();
        var names = (await users.GetByIds(authorIds, cancellationToken)).ToDictionary(user => user.Id, user => user.FullName);
        string? NameOf(Guid? userId) => userId is { } id ? names.GetValueOrDefault(id) : null;

        ContactAttemptDto ToContactAttempt(OrderEvent item)
        {
            var attempt = ContactAttempt.Parse(item.EventData!);
            return new ContactAttemptDto(item.CreatedAt, attempt.Channel, attempt.Result, item.Note, NameOf(item.CreatedBy));
        }

        var held = order.Status == OrderStatus.Delivered ? await cylinders.GetHeldBy(order.ContractId, cancellationToken) : [];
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
            detail.Messenger,
            detail.Lines,
            detail.Subtotal,
            detail.Total,
            detail.ExpectedReturnedCylindersQuantity,
            [.. order.Events.OrderBy(item => item.CreatedAt).Select(item => new TimelineEventDto(item.CreatedAt, item.Type.ToString(), item.StatusTo, item.Note, NameOf(item.CreatedBy)))],
            detail.CanRetryPayment,
            contract.Id,
            new ManagedOrderHolderDto(order.Holder.FullName, order.Holder.NationalId, order.Holder.Phone, order.Holder.Email, contract.Address),
            new ManagedOrderPayerDto(order.Payer.FullName, order.Payer.Email, order.Payer.Phone, order.Payer.CountryId, order.CustomerUserId),
            ToDto(order.Pickup),
            order.Messenger is { } messenger ? ToDto(messenger) : null,
            Order.IsDelayed(order.Status, order.StatusSince, clock.UtcNow),
            order.StatusSince,
            [.. order.Events.Where(item => item.Type == OrderEventType.ContactAttempt).OrderBy(item => item.CreatedAt).Select(ToContactAttempt)],
            order.AllowedStatuses,
            [.. order.GetReplaceable(held).Select(cylinder => cylinder.SerialNumber)],
            order.CanBeCancelled,
            detail.Refunded,
            detail.Refundable,
            order.RowVersion);
    }

    private static ManagedOrderPickupPersonDto ToDto(PickupPerson person) => new(person.FullName, person.NationalId, person.Phone);
}
