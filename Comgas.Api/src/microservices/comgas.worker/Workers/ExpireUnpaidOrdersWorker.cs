using Comgas.Application.Business.Orders;
using Comgas.BuildingBlocks.Host.Workers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Comgas.Worker.Workers;

/// <summary>Cancela, cada diez minutos, los pedidos que llevan 24 horas sin pagarse.</summary>
public sealed class ExpireUnpaidOrdersWorker(IServiceScopeFactory scopes, ILogger<ExpireUnpaidOrdersWorker> logger)
    : ScheduledWorker<ExpireUnpaidOrdersCommand, ExpireUnpaidOrdersResult>(scopes, logger)
{
    protected override TimeSpan Interval => TimeSpan.FromMinutes(10);

    protected override ExpireUnpaidOrdersCommand CreateCommand() => new();
}
