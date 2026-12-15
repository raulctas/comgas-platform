using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Orders;
using Microsoft.Extensions.Options;

namespace Comgas.Application.Business.Orders.Commands;

/// <summary>Cancela los pedidos que no se pagaron a tiempo (ExpireUnpaidOrdersWorker, cada 15 minutos).</summary>
public sealed record ExpireUnpaidOrdersCommand : Command<ExpireUnpaidOrdersResult>
{
    public int BatchSize { get; init; } = 100;
}

public sealed record ExpireUnpaidOrdersResult(int Cancelled);

/// <summary>Sección Orders: cuánto espera un pedido el pago (provisional, 60 minutos).</summary>
public sealed class OrderOptions
{
    public const string SectionName = "Orders";

    public int PaymentExpirationMinutes { get; set; } = 60;
}

public sealed class ExpireUnpaidOrdersCommandHandler(IUnitOfWork unitOfWork, IOrderRepository orders, IDateTimeProvider clock, IOptions<OrderOptions> options)
    : CommandHandler<ExpireUnpaidOrdersCommand, ExpireUnpaidOrdersResult>(unitOfWork)
{
    public override async Task<ExpireUnpaidOrdersResult> Handle(ExpireUnpaidOrdersCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var expired = await orders.GetPlacedBefore(clock.UtcNow.AddMinutes(-options.Value.PaymentExpirationMinutes), command.BatchSize, cancellationToken);
        foreach (var order in expired)
        {
            order.ExpireUnpaid(clock.UtcNow);
        }

        await UnitOfWork.CommitAsync(cancellationToken);
        return new ExpireUnpaidOrdersResult(expired.Count);
    }
}
