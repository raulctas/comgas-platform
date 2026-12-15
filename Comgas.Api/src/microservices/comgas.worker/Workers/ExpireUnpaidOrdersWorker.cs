using Comgas.Application.Business.Orders.Commands;
using Comgas.BuildingBlocks.Host.Workers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Comgas.Worker.Workers;

/// <summary>Cancela cada 15 minutos los pedidos sin pagar a tiempo.</summary>
public sealed class ExpireUnpaidOrdersWorker(IServiceScopeFactory scopes, ILogger<ExpireUnpaidOrdersWorker> logger)
    : ScheduledWorker<ExpireUnpaidOrdersCommand, ExpireUnpaidOrdersResult>(scopes, logger)
{
    protected override TimeSpan Interval => TimeSpan.FromMinutes(15);

    protected override ExpireUnpaidOrdersCommand CreateCommand() => new();
}
