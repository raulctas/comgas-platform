using Comgas.BuildingBlocks.Application.Messaging;

namespace Comgas.Application.Business.Emails.Commands.RetryOutboxEmail;

/// <summary>Vuelve a poner en cola un correo Failed, con los intentos a cero (POST ~/management/outbox-emails/{id}/retries).</summary>
public sealed record RetryOutboxEmailCommand(Guid OutboxEmailId) : Command;
