using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Payments;
using Comgas.Domain.Contracts;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;

namespace Comgas.Application.Business.Orders;

/// <summary>Arma el detalle del pedido para el pagador con los datos de catálogo (punto y municipio).</summary>
public sealed class OrderDetailMapper(ICatalogReadRepository catalog, IPaymentRepository payments, IPaymentGateway gateway)
{
    public async Task<OrderDetailDto> Map(Order order, Contract contract, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(contract);
        var location = await catalog.FindMunicipalityLocation(contract.MunicipalityId, cancellationToken);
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
            new OrderContractDto(contract.Number.Value, contract.HolderMaskedName, location?.MunicipalityName ?? string.Empty, location?.ProvinceName ?? string.Empty),
            point,
            order.HasPickupCode,
            new OrderPayerDto(order.Payer.FullName, order.Payer.EmailMasked),
            order.IsCollectedByHolder
                ? new OrderPickupPersonDto(contract.HolderMaskedName, new NationalId(order.Holder.NationalId).Masked, true)
                : new OrderPickupPersonDto(order.PickupFullName!, new NationalId(order.PickupNationalId!).Masked, false),
            [.. order.Lines.Select(line => new OrderLineDto(
                line.ProductId,
                line.ProductSlug,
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
            order.Status == OrderStatus.Placed && gateway.IsAvailable,
            order.Status == OrderStatus.Placed ? order.CreatedAt + Order.PaymentExpiresAfter : null,
            new MoneyDto(charges.Sum(charge => charge.RefundedAmount), currency),
            new MoneyDto(charges.Sum(charge => charge.RefundableAmount), currency));
    }
}
