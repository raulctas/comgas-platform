using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Comgas.Application.Business.Payments;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain;
using Comgas.Domain.Common;
using Comgas.Domain.Contracts;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;

namespace Comgas.Application.Business.Orders.Management;

/// <summary>POST ~/management/orders/{código}/cancellations: el equipo cancela un pedido sin entregar.</summary>
public sealed record CancelOrderCommand : Command<ManagedOrderDetailDto>
{
    /// <summary>El de la ruta.</summary>
    [JsonIgnore]
    public string ReservationCode { get; init; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string Reason { get; init; } = string.Empty;

    [Required]
    public int? RowVersion { get; init; }
}

public sealed class CancelOrderCommandHandler(
    IUnitOfWork unitOfWork,
    IOrderRepository orders,
    IContractRepository contracts,
    ManagedOrderDetailMapper mapper,
    IDateTimeProvider clock) : CommandHandler<CancelOrderCommand, ManagedOrderDetailDto>(unitOfWork)
{
    public override async Task<ManagedOrderDetailDto> Handle(CancelOrderCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var order = await orders.GetVersion(command.ReservationCode, command.RowVersion, cancellationToken);
        order.Cancel(command.Reason, clock.UtcNow);
        await UnitOfWork.CommitAsync(cancellationToken);
        return await mapper.Map(order, await contracts.GetById(order.ContractId, cancellationToken), cancellationToken);
    }
}

/// <summary>POST ~/management/orders/{código}/refunds: el administrador devuelve todo o una parte de lo cobrado.</summary>
public sealed record RefundOrderCommand : Command<ManagedOrderDetailDto>
{
    /// <summary>El de la ruta.</summary>
    [JsonIgnore]
    public string ReservationCode { get; init; } = string.Empty;

    [Required]
    [Range(0.01, 1_000_000)]
    public decimal? Amount { get; init; }

    [Required]
    [StringLength(500)]
    public string Reason { get; init; } = string.Empty;

    [Required]
    public int? RowVersion { get; init; }
}

/// <summary>
/// Aparta el importe en los cobros antes de pedir nada a la pasarela, y guarda lo que conteste antes de tocar el pedido:
/// así nunca se devuelve dos veces ni se pierde el rastro del dinero. Si se pagó dos veces, empieza por el último cobro.
/// </summary>
public sealed class RefundOrderCommandHandler(
    IUnitOfWork unitOfWork,
    IOrderRepository orders,
    IContractRepository contracts,
    IPaymentRepository payments,
    IPaymentGateway gateway,
    ManagedOrderDetailMapper mapper,
    IDateTimeProvider clock) : CommandHandler<RefundOrderCommand, ManagedOrderDetailDto>(unitOfWork)
{
    public override async Task<ManagedOrderDetailDto> Handle(RefundOrderCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var order = await orders.GetVersion(command.ReservationCode, command.RowVersion, cancellationToken);
        if (!gateway.IsAvailable && !(order.IsTest && gateway.TestAccountEmail is not null))
        {
            throw new ConflictException(ComgasErrors.PaymentNotAvailable, "There is no payment gateway.");
        }

        var charges = await payments.GetCharges(order.Id, cancellationToken);
        var amount = new Money(command.Amount!.Value, order.Total.CurrencyId);
        order.EnsureCanBeRefunded(amount.Amount, charges.Sum(charge => charge.RefundableAmount));
        var refunds = Allocate(charges, amount.Amount);
        await UnitOfWork.CommitAsync(cancellationToken);

        // Desde aquí se mueve dinero: ya no se cancela aunque se cierre la conexión.
        foreach (var (charge, refund) in refunds)
        {
            var result = await gateway.Refund(refund, charge.ProviderReference!, CancellationToken.None);
            refund.Complete(result.Succeeded, result.Reference, refund.Amount, result.Raw, clock.UtcNow);
            if (!result.Succeeded)
            {
                charge.ReleaseRefund(refund);
            }

            await UnitOfWork.CommitAsync(CancellationToken.None);
        }

        var refunded = refunds.Where(item => item.Refund.Status == PaymentStatus.Succeeded).Sum(item => item.Refund.Amount.Amount);
        if (refunded > 0)
        {
            order.RegisterRefund(new Money(refunded, amount.CurrencyId), charges.Sum(charge => charge.RefundableAmount), command.Reason, clock.UtcNow);
            await UnitOfWork.CommitAsync(CancellationToken.None);
        }

        if (refunded < amount.Amount)
        {
            throw new ConflictException(ComgasErrors.PaymentGatewayError, "The gateway did not refund the whole amount.");
        }

        return await mapper.Map(order, await contracts.GetById(order.ContractId, cancellationToken), cancellationToken);
    }

    /// <summary>Reparte el importe entre los cobros.</summary>
    private List<(Payment Charge, Payment Refund)> Allocate(IReadOnlyList<Payment> charges, decimal amount)
    {
        var refunds = new List<(Payment Charge, Payment Refund)>();
        foreach (var charge in charges)
        {
            var part = Math.Min(amount, charge.RefundableAmount);
            if (part > 0)
            {
                var refund = charge.StartRefund(part);
                payments.Insert(refund);
                refunds.Add((charge, refund));
                amount -= part;
            }
        }

        return refunds;
    }
}

internal static class OrderVersions
{
    /// <summary>El pedido, si sigue como estaba en la ficha: 404 si no existe y 409 (ConcurrentUpdate) si cambió después.</summary>
    public static async Task<Order> GetVersion(this IOrderRepository orders, string reservationCode, int? rowVersion, CancellationToken cancellationToken)
    {
        var order = (ReservationCode.TryParse(reservationCode, out var code) ? await orders.FindByReservationCode(code, cancellationToken) : null)
            ?? throw new NotFoundException(nameof(Order), reservationCode);
        return order.RowVersion == rowVersion ? order : throw new ConcurrentUpdateException(nameof(Order), order.ReservationCode.Value);
    }
}
