using Comgas.Application.Business.Orders.Management;
using Comgas.BuildingBlocks.Host.Workers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Comgas.Worker.Workers;

/// <summary>Marca "Sin recoger", cada diez minutos, los pedidos que llevan más de 72 horas listos.</summary>
public sealed class UncollectedOrdersWorker(IServiceScopeFactory scopes, ILogger<UncollectedOrdersWorker> logger)
    : ScheduledWorker<MarkUncollectedOrdersCommand, MarkUncollectedOrdersResult>(scopes, logger)
{
    protected override TimeSpan Interval => TimeSpan.FromMinutes(10);

    protected override MarkUncollectedOrdersCommand CreateCommand() => new();
}
