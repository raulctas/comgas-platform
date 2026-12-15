using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Orders;

namespace Comgas.Application.Business.Orders.Commands;

/// <summary>Marca "Sin recoger" los pedidos 72 h después de poder recogerlos (MarkUncollectedOrdersWorker, cada hora).</summary>
public sealed record MarkUncollectedOrdersCommand : Command<MarkUncollectedOrdersResult>
{
    public int BatchSize { get; init; } = 100;
}

public sealed record MarkUncollectedOrdersResult(int Marked);

public sealed class MarkUncollectedOrdersCommandHandler(IUnitOfWork unitOfWork, IOrderRepository orders, IDateTimeProvider clock)
    : CommandHandler<MarkUncollectedOrdersCommand, MarkUncollectedOrdersResult>(unitOfWork)
{
    public override async Task<MarkUncollectedOrdersResult> Handle(MarkUncollectedOrdersCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var due = await orders.GetNotCollectedDue(clock.UtcNow, command.BatchSize, cancellationToken);
        var marked = due.Count(order => order.MarkAsNotCollected(clock.UtcNow));
        await UnitOfWork.CommitAsync(cancellationToken);
        return new MarkUncollectedOrdersResult(marked);
    }
}
