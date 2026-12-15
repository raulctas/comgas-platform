using Comgas.BuildingBlocks.Application.Messaging;

namespace Comgas.Application.Business.Emails.Commands.SendPendingOutboxEmails;

/// <summary>Envía los correos pendientes de la cola (OutboxEmailsWorker, cada minuto).</summary>
public sealed record SendPendingOutboxEmailsCommand : Command<SendPendingOutboxEmailsResult>
{
    /// <summary>Cuántos correos como mucho en cada ejecución.</summary>
    public int BatchSize { get; init; } = 50;
}

/// <summary>Resumen de una ejecución, para el log del worker (OBS-06).</summary>
public sealed record SendPendingOutboxEmailsResult(int Processed, int Sent, int Retrying, int Failed);
