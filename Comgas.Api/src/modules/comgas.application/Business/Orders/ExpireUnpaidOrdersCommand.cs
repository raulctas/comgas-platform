using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Orders;

namespace Comgas.Application.Business.Orders;

/// <summary>Cancela los pedidos que llevan 24 horas sin pagarse (ExpireUnpaidOrdersWorker).</summary>
public sealed record ExpireUnpaidOrdersCommand : Command<ExpireUnpaidOrdersResult>
{
    /// <summary>Cuántos pedidos como mucho en cada ejecución.</summary>
    public int BatchSize { get; init; } = 100;
}

/// <summary>Resumen de una ejecución, para el log del worker (OBS-06).</summary>
public sealed record ExpireUnpaidOrdersResult(int Cancelled);

public sealed class ExpireUnpaidOrdersCommandHandler(IUnitOfWork unitOfWork, IOrderRepository orders, IDateTimeProvider clock)
    : CommandHandler<ExpireUnpaidOrdersCommand, ExpireUnpaidOrdersResult>(unitOfWork)
{
    /// <summary>A quien está en la página de pago se le deja terminar.</summary>
    private static readonly TimeSpan PaymentInProgress = TimeSpan.FromMinutes(30);

    public override async Task<ExpireUnpaidOrdersResult> Handle(ExpireUnpaidOrdersCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var now = clock.UtcNow;
        var unpaid = await orders.GetUnpaid(now - Order.PaymentExpiresAfter, now - PaymentInProgress, command.BatchSize, cancellationToken);
        var cancelled = unpaid.Count(order => order.ExpireUnpaid(now));
        await UnitOfWork.CommitAsync(cancellationToken);
        return new ExpireUnpaidOrdersResult(cancelled);
    }
}
