using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Domain.Exceptions;

namespace Comgas.Domain.Emails;

/// <summary>
/// Correo en la cola de envío (OutboxEmails). Los casos de uso lo dejan en cola en la misma transacción que el cambio
/// que lo provoca, y el worker lo envía después con reintentos: si el SMTP falla, el cambio no se pierde.
/// </summary>
public sealed class OutboxEmail : AggregateRoot
{
    public const int MaxAttempts = 5;
    public const int RecipientEmailMaxLength = 254;
    public const int TemplateCodeMaxLength = 50;
    public const int AttachmentKindMaxLength = 50;
    public const int LastErrorMaxLength = 2000;
    public const int CorrelationIdLength = 32;

    /// <summary>Espera antes de cada reintento: 1, 5, 15 y 60 minutos.</summary>
    private static readonly TimeSpan[] RetryDelays =
        [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15), TimeSpan.FromMinutes(60)];

    /// <summary>Para EF Core.</summary>
    private OutboxEmail()
    {
        RecipientEmail = string.Empty;
        TemplateCode = string.Empty;
        LanguageCode = EmailLanguage.Spanish;
        TemplateData = "{}";
    }

    private OutboxEmail(string recipientEmail, string templateCode, string languageCode, string templateData)
    {
        RecipientEmail = recipientEmail;
        TemplateCode = templateCode;
        LanguageCode = languageCode;
        TemplateData = templateData;
        Status = OutboxEmailStatus.Pending;
    }

    public string RecipientEmail { get; private set; }

    public string TemplateCode { get; private set; }

    public string LanguageCode { get; private set; }

    /// <summary>Datos de la plantilla en JSON (un objeto con valores de texto). Se vacía pasado el plazo de conservación.</summary>
    public string TemplateData { get; private set; }

    /// <summary>Qué adjunto lleva (por ejemplo, la factura en PDF); lo genera el worker al enviarlo.</summary>
    public string? AttachmentKind { get; private set; }

    /// <summary>Identificador de la petición que lo dejó en cola, para seguirlo en los logs.</summary>
    public string? CorrelationId { get; private set; }

    public OutboxEmailStatus Status { get; private set; }

    public int AttemptsQuantity { get; private set; }

    public string? LastError { get; private set; }

    /// <summary>Cuándo se puede volver a intentar tras un fallo; null si se puede enviar ya.</summary>
    public DateTime? NextAttemptAt { get; private set; }

    public DateTime? SentAt { get; private set; }

    public static OutboxEmail Queue(
        string recipientEmail,
        string templateCode,
        string? languageCode,
        string templateData,
        string? correlationId = null,
        string? attachmentKind = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipientEmail);
        ArgumentException.ThrowIfNullOrWhiteSpace(templateData);
        if (!EmailTemplateCode.All.Contains(templateCode))
        {
            throw new ArgumentException($"Unknown email template '{templateCode}'.", nameof(templateCode));
        }

        return new OutboxEmail(recipientEmail.Trim(), templateCode, EmailLanguage.Normalize(languageCode), templateData)
        {
            CorrelationId = correlationId,
            AttachmentKind = attachmentKind,
        };
    }

    public void MarkAsSent(DateTime sentAt)
    {
        Status = OutboxEmailStatus.Sent;
        SentAt = sentAt;
        NextAttemptAt = null;
        LastError = null;
    }

    /// <summary>Al quinto intento fallido pasa a Failed y solo un administrador puede volver a ponerlo en cola.</summary>
    public void RegisterFailedAttempt(string error, DateTime failedAt)
    {
        ArgumentNullException.ThrowIfNull(error);
        AttemptsQuantity++;
        LastError = error.Length > LastErrorMaxLength ? error[..LastErrorMaxLength] : error;
        if (AttemptsQuantity >= MaxAttempts)
        {
            Status = OutboxEmailStatus.Failed;
            NextAttemptAt = null;
        }
        else
        {
            NextAttemptAt = failedAt + RetryDelays[AttemptsQuantity - 1];
        }
    }

    /// <summary>Vuelve a poner en cola un correo Failed, con los intentos a cero (RetryOutboxEmailCommand).</summary>
    public void Retry()
    {
        if (Status != OutboxEmailStatus.Failed)
        {
            throw new ComgasException(ComgasErrors.OutboxEmailNotFailed, "Only failed emails can be retried.");
        }

        Status = OutboxEmailStatus.Pending;
        AttemptsQuantity = 0;
        LastError = null;
        NextAttemptAt = null;
    }
}
