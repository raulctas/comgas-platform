namespace Comgas.Application.Business.Emails;

/// <summary>Un correo listo para enviar: HTML y texto plano, con sus adjuntos.</summary>
public sealed record EmailMessage(
    string To,
    string Subject,
    string HtmlBody,
    string TextBody,
    IReadOnlyList<EmailAttachment> Attachments);

/// <summary>
/// Adjunto de un correo. Con <see cref="ContentId"/> va incrustado en el HTML (src="cid:...") y no como fichero, como el QR.
/// </summary>
public sealed record EmailAttachment(string FileName, string ContentType, ReadOnlyMemory<byte> Content, string? ContentId = null);

/// <summary>Asunto y cuerpos de un correo a partir de su plantilla.</summary>
public sealed record RenderedEmail(string Subject, string HtmlBody, string TextBody);
