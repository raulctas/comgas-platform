using Comgas.Application.Business.Invoices.Commands;
using Comgas.BuildingBlocks.Host.Workers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Comgas.Worker.Workers;

/// <summary>Cada minuto, envía al proveedor de facturación electrónica las facturas pendientes.</summary>
public sealed class ElectronicInvoicesWorker(IServiceScopeFactory scopes, ILogger<ElectronicInvoicesWorker> logger)
    : ScheduledWorker<SendPendingElectronicInvoicesCommand, SendPendingElectronicInvoicesResult>(scopes, logger)
{
    protected override TimeSpan Interval => TimeSpan.FromMinutes(1);

    protected override SendPendingElectronicInvoicesCommand CreateCommand() => new();
}
