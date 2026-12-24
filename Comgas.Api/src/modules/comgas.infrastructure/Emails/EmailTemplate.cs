namespace Comgas.Infrastructure.Emails;

/// <summary>
/// Plantilla de un correo en un idioma (Emails/Templates/&lt;clave&gt;.&lt;idioma&gt;.txt). Formato:
/// <code>
/// subject: Pedido {reservationCode} entregado
/// subject?creditNoteNumber: Nota de crédito {creditNoteNumber}   (asunto alternativo si hay ese dato)
/// action: Ver mi pedido | {orderUrl}                            (botón, opcional)
/// action?hasAccount: Ver mi pedido | {orderUrl}                 (botón que solo sale si hay ese dato)
/// ---
/// Párrafos separados por una línea en blanco. {dato} se sustituye por su valor.
/// ?dato Párrafo que solo sale si hay ese dato.
/// [image:qr]                                                    (imagen incrustada, solo en HTML)
/// - Las líneas que empiezan por guion forman una lista.
/// </code>
/// </summary>
internal sealed class EmailTemplate
{
    private const string Separator = "---";

    private EmailTemplate(IReadOnlyList<(string? Condition, string Text)> subjects, string? actionCondition, string? actionText, string? actionUrl, IReadOnlyList<string> paragraphs)
    {
        Subjects = subjects;
        ActionCondition = actionCondition;
        ActionText = actionText;
        ActionUrl = actionUrl;
        Paragraphs = paragraphs;
    }

    /// <summary>Asuntos con su condición; el último sin condición es el de por defecto.</summary>
    public IReadOnlyList<(string? Condition, string Text)> Subjects { get; }

    /// <summary>El dato que hace falta para que salga el botón; null si sale siempre.</summary>
    public string? ActionCondition { get; }

    public string? ActionText { get; }

    public string? ActionUrl { get; }

    public IReadOnlyList<string> Paragraphs { get; }

    public static EmailTemplate Parse(string name, string content)
    {
        var lines = content.ReplaceLineEndings("\n").Split('\n');
        var separator = Array.IndexOf(lines, Separator);
        if (separator < 0)
        {
            throw new FormatException($"Email template '{name}' has no '{Separator}' line between its header and its body.");
        }

        var subjects = new List<(string?, string)>();
        string? actionCondition = null, actionText = null, actionUrl = null;
        foreach (var line in lines[..separator].Where(line => line.Length > 0))
        {
            var colon = line.IndexOf(':', StringComparison.Ordinal);
            var key = colon < 0 ? line : line[..colon];
            var value = colon < 0 ? string.Empty : line[(colon + 1)..].Trim();
            if (key == "subject")
            {
                subjects.Add((null, value));
            }
            else if (key.StartsWith("subject?", StringComparison.Ordinal))
            {
                subjects.Insert(0, (key["subject?".Length..], value));
            }
            else if ((key == "action" || key.StartsWith("action?", StringComparison.Ordinal)) && value.Contains('|', StringComparison.Ordinal))
            {
                actionCondition = key == "action" ? null : key["action?".Length..];
                actionText = value[..value.IndexOf('|', StringComparison.Ordinal)].Trim();
                actionUrl = value[(value.IndexOf('|', StringComparison.Ordinal) + 1)..].Trim();
            }
            else
            {
                throw new FormatException($"Email template '{name}' has an unknown header line '{line}'.");
            }
        }

        if (subjects.All(subject => subject.Item1 is not null))
        {
            throw new FormatException($"Email template '{name}' has no subject.");
        }

        var paragraphs = string.Join('\n', lines[(separator + 1)..])
            .Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return new EmailTemplate(subjects, actionCondition, actionText, actionUrl, paragraphs);
    }
}
