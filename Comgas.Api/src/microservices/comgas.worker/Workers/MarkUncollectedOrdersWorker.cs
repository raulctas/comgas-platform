using Comgas.Application.Business.Orders.Commands;
using Comgas.BuildingBlocks.Host.Workers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Comgas.Worker.Workers;

/// <summary>Cada hora, marca "Sin recoger" los pedidos 72 h después de poder recogerlos.</summary>
public sealed class MarkUncollectedOrdersWorker(IServiceScopeFactory scopes, ILogger<MarkUncollectedOrdersWorker> logger)
    : ScheduledWorker<MarkUncollectedOrdersCommand, MarkUncollectedOrdersResult>(scopes, logger)
{
    protected override TimeSpan Interval => TimeSpan.FromHours(1);

    protected override MarkUncollectedOrdersCommand CreateCommand() => new();
}
