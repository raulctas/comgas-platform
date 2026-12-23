using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Comgas.Application.Business.Emails;
using Comgas.Domain.Emails;
using Microsoft.Extensions.Options;

namespace Comgas.Infrastructure.Emails;

/// <summary>
/// Rellena las plantillas de Emails/Templates con los datos del correo y las mete en el diseño común: cabecera con la
/// marca, botón, y pie con contacto, preguntas frecuentes y datos legales. Da la versión HTML y la de texto plano.
/// </summary>
public sealed partial class EmailTemplateRenderer : IEmailRenderer
{
    private const string ResourcePrefix = "EmailTemplates.";
    private const string Navy = "#1b2a4a";
    private const string Orange = "#f28c28";

    private static readonly Lazy<IReadOnlyDictionary<string, EmailTemplate>> Templates = new(LoadTemplates);

    private readonly EmailOptions _options;

    public EmailTemplateRenderer(IOptions<EmailOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options.Value;
    }

    /// <summary>Clave y idioma de cada plantilla incluida (contract.created.es...).</summary>
    public static IReadOnlyCollection<string> TemplateNames => [.. Templates.Value.Keys];

    public RenderedEmail Render(string templateCode, string languageCode, string templateData)
    {
        var language = EmailLanguage.Normalize(languageCode);
        if (!Templates.Value.TryGetValue($"{templateCode}.{language}", out var template))
        {
            throw new InvalidOperationException($"There is no email template '{templateCode}' in '{language}'.");
        }

        var data = ReadData(templateData);
        data.TryAdd("webUrl", _options.WebUrl);
        data.TryAdd("faqUrl", $"{_options.WebUrl}/faq");

        var subject = template.Subjects.First(candidate => candidate.Condition is null || HasValue(data, candidate.Condition)).Text;
        var paragraphs = template.Paragraphs
            .Select(paragraph => (Text: paragraph, Condition: Conditional().Match(paragraph)))
            .Where(paragraph => !paragraph.Condition.Success || HasValue(data, paragraph.Condition.Groups["key"].Value))
            .Select(paragraph => paragraph.Condition.Success ? paragraph.Condition.Groups["text"].Value : paragraph.Text)
            .ToList();
        var hasAction = template.ActionText is not null && (template.ActionCondition is null || HasValue(data, template.ActionCondition));
        var footer = Footer(language);

        return new RenderedEmail(
            Fill(subject, data, html: false),
            Html(hasAction ? template : null, paragraphs, footer, data, language),
            Text(hasAction ? template : null, paragraphs, footer, data));
    }

    private static string Html(EmailTemplate? action, IReadOnlyList<string> paragraphs, IReadOnlyList<string> footer, Dictionary<string, string> data, string language)
    {
        var body = new StringBuilder();
        foreach (var paragraph in paragraphs)
        {
            var image = Image().Match(paragraph);
            if (image.Success)
            {
                body.Append(CultureInfo.InvariantCulture, $"<p style=\"text-align:center\"><img src=\"cid:{image.Groups["id"].Value}\" alt=\"\" width=\"220\" height=\"220\"></p>");
            }
            else if (paragraph.StartsWith("- ", StringComparison.Ordinal))
            {
                var items = paragraph.Split('\n').Select(item => $"<li>{Fill(item.TrimStart('-', ' '), data, html: true)}</li>");
                body.Append(CultureInfo.InvariantCulture, $"<ul style=\"margin:0 0 16px;padding-left:20px\">{string.Concat(items)}</ul>");
            }
            else
            {
                body.Append(CultureInfo.InvariantCulture, $"<p style=\"margin:0 0 16px\">{Fill(paragraph, data, html: true).Replace("\n", "<br>", StringComparison.Ordinal)}</p>");
            }
        }

        if (action is not null)
        {
            body.Append(CultureInfo.InvariantCulture, $"<p style=\"margin:24px 0\"><a href=\"{Fill(action.ActionUrl!, data, html: true)}\" style=\"background:{Orange};color:{Navy};font-weight:bold;text-decoration:none;padding:12px 20px;border-radius:6px;display:inline-block\">{Fill(action.ActionText!, data, html: true)}</a></p>");
        }

        var footerHtml = string.Join("<br>", footer.Select(line => Fill(line, data, html: true)));
        return $"""
            <!DOCTYPE html>
            <html lang="{language}"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width"></head>
            <body style="margin:0;padding:0;background:#f4f5f7;font-family:Arial,Helvetica,sans-serif;color:{Navy}">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0"><tr><td align="center" style="padding:24px 12px">
            <table role="presentation" width="600" cellpadding="0" cellspacing="0" style="max-width:600px;background:#ffffff;border-radius:8px">
            <tr><td style="background:{Navy};padding:20px 24px;border-radius:8px 8px 0 0"><span style="color:#ffffff;font-size:22px;font-weight:bold;letter-spacing:1px">COM<span style="color:{Orange}">GAS</span></span></td></tr>
            <tr><td style="padding:24px;font-size:15px;line-height:1.5">{body}</td></tr>
            <tr><td style="padding:16px 24px;border-top:1px solid #e1e4ea;font-size:12px;line-height:1.5;color:#5b6475">{footerHtml}</td></tr>
            </table></td></tr></table></body></html>
            """;
    }

    private static string Text(EmailTemplate? action, IReadOnlyList<string> paragraphs, IReadOnlyList<string> footer, Dictionary<string, string> data)
    {
        var parts = paragraphs.Where(paragraph => !Image().IsMatch(paragraph)).Select(paragraph => Fill(paragraph, data, html: false)).ToList();
        if (action is not null)
        {
            parts.Add($"{Fill(action.ActionText!, data, html: false)}: {Fill(action.ActionUrl!, data, html: false)}");
        }

        parts.Add("--");
        parts.Add(string.Join('\n', footer.Select(line => Fill(line, data, html: false))));
        return string.Join("\n\n", parts);
    }

    private List<string> Footer(string language)
    {
        var english = language == EmailLanguage.English;
        var lines = new List<string>
        {
            english
                ? "Questions? See the FAQ at {faqUrl} or reply to this email."
                : "¿Dudas? Consulta las preguntas frecuentes en {faqUrl} o responde a este correo.",
        };
        if (!string.IsNullOrWhiteSpace(_options.ContactPhone))
        {
            lines.Add(english ? $"Phone: {_options.ContactPhone}" : $"Teléfono: {_options.ContactPhone}");
        }

        var taxId = string.IsNullOrWhiteSpace(_options.SellerTaxId) ? string.Empty : $", RNC {_options.SellerTaxId}";
        lines.Add(english
            ? $"Sold and invoiced by {_options.SellerLegalName}{taxId}, Free Trade Zone of the Dominican Republic. Delivery in Cuba by COMGAS SURL."
            : $"Vende y factura {_options.SellerLegalName}{taxId}, Zona Franca de República Dominicana. Entrega en Cuba: COMGAS SURL.");
        return lines;
    }

    /// <summary>Sustituye cada {dato}; los valores van escapados en HTML. Un dato que falta es un error.</summary>
    private static string Fill(string text, Dictionary<string, string> data, bool html) =>
        Placeholder().Replace(html ? Bold().Replace(WebUtility.HtmlEncode(text), "<strong>$1</strong>") : Bold().Replace(text, "$1"), match =>
        {
            var key = match.Groups["key"].Value;
            if (!data.TryGetValue(key, out var value))
            {
                throw new InvalidOperationException($"The email data has no '{key}'.");
            }

            return html ? WebUtility.HtmlEncode(value).Replace("\n", "<br>", StringComparison.Ordinal) : value;
        });

    private static Dictionary<string, string> ReadData(string templateData)
    {
        using var document = JsonDocument.Parse(templateData);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidOperationException("The email data must be a JSON object.");
        }

        return document.RootElement.EnumerateObject().ToDictionary(
            property => property.Name,
            property => property.Value.ValueKind == JsonValueKind.String ? property.Value.GetString()! : property.Value.GetRawText(),
            StringComparer.Ordinal);
    }

    private static bool HasValue(Dictionary<string, string> data, string key) =>
        data.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value);

    private static Dictionary<string, EmailTemplate> LoadTemplates()
    {
        var assembly = typeof(EmailTemplateRenderer).Assembly;
        var templates = new Dictionary<string, EmailTemplate>(StringComparer.Ordinal);
        foreach (var resource in assembly.GetManifestResourceNames().Where(name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal)))
        {
            var name = resource[ResourcePrefix.Length..^".txt".Length];
            using var reader = new StreamReader(assembly.GetManifestResourceStream(resource)!, Encoding.UTF8);
            templates[name] = EmailTemplate.Parse(name, reader.ReadToEnd());
        }

        return templates;
    }

    [GeneratedRegex(@"\{(?<key>[A-Za-z][A-Za-z0-9]*)\}")]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"^\?(?<key>[A-Za-z][A-Za-z0-9]*) (?<text>.*)$", RegexOptions.Singleline)]
    private static partial Regex Conditional();

    [GeneratedRegex(@"^\[image:(?<id>[a-z0-9-]+)\]$")]
    private static partial Regex Image();

    [GeneratedRegex(@"\*\*(.+?)\*\*")]
    private static partial Regex Bold();
}
