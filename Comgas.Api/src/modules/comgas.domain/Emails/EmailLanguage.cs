namespace Comgas.Domain.Emails;

/// <summary>Idiomas de los correos: español (por defecto) e inglés.</summary>
public static class EmailLanguage
{
    public const string Spanish = "es";
    public const string English = "en";

    public static IReadOnlyList<string> All { get; } = [Spanish, English];

    /// <summary>El idioma pedido si es uno de los admitidos; si no, español.</summary>
    public static string Normalize(string? languageCode) =>
        All.FirstOrDefault(language => string.Equals(language, languageCode, StringComparison.OrdinalIgnoreCase)) ?? Spanish;
}
