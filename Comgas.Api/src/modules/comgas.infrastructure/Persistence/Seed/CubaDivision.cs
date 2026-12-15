using System.Globalization;
using System.Text;

namespace Comgas.Infrastructure.Persistence.Seed;

/// <summary>
/// Provincias y municipios de Cuba (Seed/municipalities.csv), con identificadores Guid v7 fijos: iguales en todos los
/// entornos, para que las migraciones los siembren con HasData y los tests puedan usarlos.
/// </summary>
public static class CubaDivision
{
    private static readonly Lazy<IReadOnlyList<MunicipalityRow>> AllRows = new(Load);

    public static IReadOnlyList<MunicipalityRow> Rows => AllRows.Value;

    public static IReadOnlyList<(Guid Id, string Name)> Provinces =>
        [.. Rows.DistinctBy(row => row.ProvinceNumber).Select(row => (ProvinceId(row.ProvinceNumber), row.Province))];

    public static Guid ProvinceId(int provinceNumber) =>
        Guid.Parse(string.Create(CultureInfo.InvariantCulture, $"0193e2c0-0000-7000-8000-{provinceNumber:D12}"));

    public static Guid MunicipalityId(int provinceNumber, int municipalityNumber) =>
        Guid.Parse(string.Create(CultureInfo.InvariantCulture, $"0193e2c0-0001-7000-8000-{provinceNumber:D4}{municipalityNumber:D8}"));

    private static List<MunicipalityRow> Load()
    {
        using var stream = typeof(CubaDivision).Assembly.GetManifestResourceStream("Seed.municipalities.csv")!;
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return [.. reader.ReadToEnd().ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(1)
            .Select(line => line.Split(';'))
            .Select(fields => new MunicipalityRow(
                int.Parse(fields[0], CultureInfo.InvariantCulture),
                fields[1],
                int.Parse(fields[2], CultureInfo.InvariantCulture),
                fields[3]))];
    }
}

/// <summary>Una fila de Seed/municipalities.csv.</summary>
public sealed record MunicipalityRow(int ProvinceNumber, string Province, int MunicipalityNumber, string Municipality)
{
    public Guid ProvinceId => CubaDivision.ProvinceId(ProvinceNumber);

    public Guid MunicipalityId => CubaDivision.MunicipalityId(ProvinceNumber, MunicipalityNumber);
}
