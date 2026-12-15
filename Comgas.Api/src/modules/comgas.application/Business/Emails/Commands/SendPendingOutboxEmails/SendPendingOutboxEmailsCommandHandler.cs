using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Emails;

namespace Comgas.Application.Business.Emails.Commands.SendPendingOutboxEmails;

/// <summary>
/// Envía uno a uno los correos listos y guarda tras cada uno, para que un corte a mitad no repita los ya enviados. Un
/// fallo (plantilla, adjunto o SMTP) cuenta como intento y el correo se reintenta más tarde.
/// </summary>
public sealed class SendPendingOutboxEmailsCommandHandler(
    IUnitOfWork unitOfWork,
    IOutboxEmailRepository outboxEmails,
    IEmailRenderer renderer,
    IEmailSender sender,
    IEnumerable<IEmailAttachmentProvider> attachmentProviders,
    IDateTimeProvider clock) : CommandHandler<SendPendingOutboxEmailsCommand, SendPendingOutboxEmailsResult>(unitOfWork)
{
    public override async Task<SendPendingOutboxEmailsResult> Handle(SendPendingOutboxEmailsCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var emails = await outboxEmails.GetReadyToSend(clock.UtcNow, command.BatchSize, cancellationToken);
        int sent = 0, retrying = 0, failed = 0;
        foreach (var email in emails)
        {
            try
            {
                await Send(email, cancellationToken);
                email.MarkAsSent(clock.UtcNow);
                sent++;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                email.RegisterFailedAttempt($"{exception.GetType().Name}: {exception.Message}", clock.UtcNow);
                if (email.Status == OutboxEmailStatus.Failed)
                {
                    failed++;
                }
                else
                {
                    retrying++;
                }
            }

            await UnitOfWork.CommitAsync(cancellationToken);
        }

        return new SendPendingOutboxEmailsResult(emails.Count, sent, retrying, failed);
    }

    private async Task Send(OutboxEmail email, CancellationToken cancellationToken)
    {
        var rendered = renderer.Render(email.TemplateCode, email.LanguageCode, email.TemplateData);
        IReadOnlyList<EmailAttachment> attachments = [];
        if (email.AttachmentKind is not null)
        {
            var provider = attachmentProviders.FirstOrDefault(candidate => candidate.Kind == email.AttachmentKind)
                ?? throw new InvalidOperationException($"No attachment provider for '{email.AttachmentKind}'.");
            attachments = await provider.GetAttachments(email, cancellationToken);
        }

        await sender.SendAsync(new EmailMessage(email.RecipientEmail, rendered.Subject, rendered.HtmlBody, rendered.TextBody, attachments), cancellationToken);
    }
}
