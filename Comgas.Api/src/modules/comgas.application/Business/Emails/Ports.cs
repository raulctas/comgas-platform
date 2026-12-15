using Comgas.Domain.Emails;

namespace Comgas.Application.Business.Emails;

/// <summary>Envía un correo (SMTP en infraestructura). Lanza una excepción si no se ha podido entregar al servidor.</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}

/// <summary>Plantillas de los correos en español e inglés (pestaña Correos).</summary>
public interface IEmailRenderer
{
    /// <summary>Lanza una excepción si la plantilla no existe o le falta algún dato.</summary>
    RenderedEmail Render(string templateCode, string languageCode, string templateData);
}

/// <summary>Genera los adjuntos de un tipo (la factura en PDF, el QR, el Excel de conciliación) al enviar el correo.</summary>
public interface IEmailAttachmentProvider
{
    string Kind { get; }

    Task<IReadOnlyList<EmailAttachment>> GetAttachments(OutboxEmail email, CancellationToken cancellationToken);
}
