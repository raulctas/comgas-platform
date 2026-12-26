using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Payments;
using Comgas.Domain.Contracts;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;

namespace Comgas.Application.Business.Orders;

/// <summary>Arma el detalle del pedido para el pagador con los datos de catálogo (el punto).</summary>
public sealed class OrderDetailMapper(ICatalogReadRepository catalog, IPaymentRepository payments, PaymentAvailability availability)
{
    public async Task<OrderDetailDto> Map(Order order, Contract contract, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(contract);
        var point = await catalog.FindPickupPoint(order.PickupPointId, cancellationToken);
        var charges = await payments.GetCharges(order.Id, cancellationToken);
        var currency = order.Total.CurrencyId;
        return new OrderDetailDto(
            order.ReservationCode.Value,
            order.Status,
            order.CreatedAt,
            order.PaidAt,
            order.PickupAvailableFrom,
            order.NotCollectedAt is not null,
            order.DeliveredAt,
            order.CancelledAt,
            new OrderContractDto(contract.Number.Value),
            point,
            order.HasPickupCode,
            new OrderPayerDto(order.Payer.FullName, order.Payer.EmailMasked),
            ToDto(order.Pickup),
            order.Messenger is { } messenger ? ToDto(messenger) : null,
            [.. order.Lines.Select(line => new OrderLineDto(
                line.ProductId,
                line.ProductSlug,
                new LocalizedTextDto(line.ProductName, line.ProductNameEnglish),
                line.ProductType,
                new MoneyDto(line.UnitPriceAmount, currency),
                line.ItemsQuantity,
                new MoneyDto(line.LineTotalAmount, currency)))],
            new MoneyDto(order.Subtotal.Amount, currency),
            new MoneyDto(order.Total.Amount, currency),
            order.ExpectedReturnedCylindersQuantity,
            // Sin la nota: el motivo de un cambio de estado es para el equipo de COMGAS.
            [.. order.Events.Where(item => item.IsVisibleToPayer).OrderBy(item => item.CreatedAt)
                .Select(item => new TimelineEventDto(item.CreatedAt, item.Type.ToString(), item.StatusTo, null))],
            order.Status == OrderStatus.Placed && await availability.IsAvailableFor(order, cancellationToken),
            order.Status == OrderStatus.Placed ? order.CreatedAt + Order.PaymentExpiresAfter : null,
            new MoneyDto(charges.Sum(charge => charge.RefundedAmount), currency),
            new MoneyDto(charges.Sum(charge => charge.RefundableAmount), currency));
    }

    private static OrderPickupPersonDto ToDto(PickupPerson person) =>
        new(person.ContactId, person.FullName, new NationalId(person.NationalId).Masked, person.Phone);
}
