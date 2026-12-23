using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Orders;

namespace Comgas.Application.Business.Orders.Management;

/// <summary>Marca "Sin recoger" los pedidos que llevan más de 72 horas listos (UncollectedOrdersWorker).</summary>
public sealed record MarkUncollectedOrdersCommand : Command<MarkUncollectedOrdersResult>
{
    /// <summary>Cuántos pedidos como mucho en cada ejecución.</summary>
    public int BatchSize { get; init; } = 100;
}

/// <summary>Resumen de una ejecución, para el log del worker (OBS-06).</summary>
public sealed record MarkUncollectedOrdersResult(int Marked);

public sealed class MarkUncollectedOrdersCommandHandler(IUnitOfWork unitOfWork, IOrderRepository orders, IDateTimeProvider clock)
    : CommandHandler<MarkUncollectedOrdersCommand, MarkUncollectedOrdersResult>(unitOfWork)
{
    public override async Task<MarkUncollectedOrdersResult> Handle(MarkUncollectedOrdersCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var now = clock.UtcNow;
        var due = await orders.GetUncollected(now - Order.NotCollectedAfter, command.BatchSize, cancellationToken);
        var marked = due.Count(order => order.MarkAsNotCollected(now));
        await UnitOfWork.CommitAsync(cancellationToken);
        return new MarkUncollectedOrdersResult(marked);
    }
}
