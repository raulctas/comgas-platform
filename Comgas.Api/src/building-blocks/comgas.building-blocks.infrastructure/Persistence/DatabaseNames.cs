using System.Text.RegularExpressions;

namespace Comgas.BuildingBlocks.Infrastructure.Persistence;

/// <summary>Nombres de la base de datos según el modelo de datos (BD-02, BD-07, BD-11).</summary>
public static partial class DatabaseNames
{
    /// <summary>Longitud máxima de un identificador en MySQL.</summary>
    public const int MaxIdentifierLength = 64;

    /// <summary>De PascalCase a Pascal_Snake: HolderPhone → Holder_Phone, NationalId → National_ID, ElectronicNCF → Electronic_NCF.</summary>
    public static string PascalSnake(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        return string.Join('_', Words(name).Select(word => word == "Id" ? "ID" : word));
    }

    /// <summary>Plural inglés de un nombre de tipo: OrderStatus → OrderStatuses, Category → Categories, WeekDay → WeekDays.</summary>
    public static string Pluralize(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        if (name.EndsWith('s'))
        {
            return name + "es";
        }

        if (name.EndsWith('y') && name.Length > 1 && !"aeiou".Contains(name[^2], StringComparison.Ordinal))
        {
            return name[..^1] + "ies";
        }

        return name + "s";
    }

    /// <summary>Texto legible de un valor de enumerado: ReadyForPickup → Ready for pickup.</summary>
    public static string Humanize(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        var words = Words(name);
        return string.Join(' ', words.Select((word, index) => index == 0 || IsAcronym(word) ? word : word.ToLowerInvariant()));
    }

    private static string[] Words(string name) => WordBoundary().Split(name);

    private static bool IsAcronym(string word) => word.Length > 1 && word.All(char.IsUpper);

    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])")]
    private static partial Regex WordBoundary();
}
