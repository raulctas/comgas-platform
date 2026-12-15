using Comgas.Application.Business.Emails.Commands.SendPendingOutboxEmails;
using Comgas.BuildingBlocks.Host.Workers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Comgas.Worker.Workers;

/// <summary>Envía los correos pendientes cada minuto.</summary>
public sealed class OutboxEmailsWorker(IServiceScopeFactory scopes, ILogger<OutboxEmailsWorker> logger)
    : ScheduledWorker<SendPendingOutboxEmailsCommand, SendPendingOutboxEmailsResult>(scopes, logger)
{
    protected override TimeSpan Interval => TimeSpan.FromMinutes(1);

    protected override SendPendingOutboxEmailsCommand CreateCommand() => new();
}
