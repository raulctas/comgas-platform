namespace Comgas.BuildingBlocks.Infrastructure.Persistence.Enumerations;

/// <summary>
/// Fila de una tabla de enumerado (BD-10): ID_&lt;Tipo&gt;, &lt;Tipo&gt;_Code y &lt;Tipo&gt;_Description, sembrada desde el enum de C#.
/// No es una entidad: no tiene auditoría ni borrado lógico.
/// </summary>
public sealed class EnumerationRow<TEnum>
    where TEnum : struct, Enum
{
    public EnumerationRow(TEnum id)
    {
        Id = id;
        Code = id.ToString();
        Description = DatabaseNames.Humanize(Code);
    }

    /// <summary>Para EF Core.</summary>
    private EnumerationRow()
    {
        Code = string.Empty;
        Description = string.Empty;
    }

    public TEnum Id { get; private init; }

    public string Code { get; private init; }

    public string Description { get; private init; }
}
