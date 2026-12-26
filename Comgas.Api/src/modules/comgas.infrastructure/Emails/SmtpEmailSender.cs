using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using Comgas.Application.Business.Emails;
using Microsoft.Extensions.Options;

namespace Comgas.Infrastructure.Emails;

/// <summary>Envía los correos por SMTP: texto plano y HTML alternativos, con los adjuntos incrustados o como fichero.</summary>
public sealed class SmtpEmailSender(IOptions<SmtpOptions> smtpOptions, IOptions<EmailOptions> emailOptions) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        var smtp = smtpOptions.Value;
        var email = emailOptions.Value;

        using var mail = new MailMessage
        {
            From = new MailAddress(email.FromAddress, email.FromName),
            Subject = message.Subject,
            SubjectEncoding = Encoding.UTF8,
            BodyEncoding = Encoding.UTF8,
            HeadersEncoding = Encoding.UTF8,
        };
        mail.To.Add(message.To);
        // SmtpClient no lo pone, y la falta de identificador puede contar como señal de spam.
        mail.Headers.Add("Message-ID", $"<{Guid.NewGuid():N}@{mail.From.Host}>");
        if (!string.IsNullOrWhiteSpace(email.ReplyToAddress))
        {
            mail.ReplyToList.Add(email.ReplyToAddress);
        }

        mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(message.TextBody, Encoding.UTF8, MediaTypeNames.Text.Plain));
        var html = AlternateView.CreateAlternateViewFromString(message.HtmlBody, Encoding.UTF8, MediaTypeNames.Text.Html);
        foreach (var attachment in message.Attachments)
        {
            var content = new MemoryStream(attachment.Content.ToArray());
            if (attachment.ContentId is null)
            {
                mail.Attachments.Add(new Attachment(content, attachment.FileName, attachment.ContentType));
            }
            else
            {
                html.LinkedResources.Add(new LinkedResource(content, attachment.ContentType) { ContentId = attachment.ContentId });
            }
        }

        mail.AlternateViews.Add(html);

        using var client = new SmtpClient(smtp.Host, smtp.Port)
        {
            EnableSsl = smtp.EnableSsl,
            Timeout = smtp.TimeoutMilliseconds,
            DeliveryMethod = SmtpDeliveryMethod.Network,
        };
        if (!string.IsNullOrEmpty(smtp.UserName))
        {
            client.Credentials = new NetworkCredential(smtp.UserName, smtp.Password);
        }

        await client.SendMailAsync(mail, cancellationToken);
    }
}
