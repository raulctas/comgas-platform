using Microsoft.EntityFrameworkCore;

namespace Comgas.BuildingBlocks.Infrastructure.Persistence.Enumerations;

public static class EnumerationModelBuilderExtensions
{
    /// <summary>Longitud de &lt;Tipo&gt;_Code.</summary>
    public const int CodeLength = 50;

    /// <summary>Longitud de &lt;Tipo&gt;_Description.</summary>
    public const int DescriptionLength = 100;

    /// <summary>
    /// Crea la tabla de un enumerado (OrderStatus → OrderStatuses con ID_Order_Status) y la siembra con sus valores. El enum
    /// tiene que ser byte, porque la columna es TINYINT UNSIGNED.
    /// </summary>
    public static ModelBuilder HasEnumerationTable<TEnum>(this ModelBuilder modelBuilder)
        where TEnum : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        if (Enum.GetUnderlyingType(typeof(TEnum)) != typeof(byte))
        {
            throw new ArgumentException($"{typeof(TEnum).Name} must be a byte enum to be stored as TINYINT UNSIGNED.", nameof(modelBuilder));
        }

        var typeName = typeof(TEnum).Name;
        var columnPrefix = DatabaseNames.PascalSnake(typeName);
        modelBuilder.Entity<EnumerationRow<TEnum>>(row =>
        {
            row.ToTable(DatabaseNames.Pluralize(typeName));
            row.HasKey(enumeration => enumeration.Id);
            row.Property(enumeration => enumeration.Id).HasColumnName($"ID_{columnPrefix}").ValueGeneratedNever();
            row.Property(enumeration => enumeration.Code).HasColumnName($"{columnPrefix}_Code").HasMaxLength(CodeLength).IsRequired();
            row.Property(enumeration => enumeration.Description)
                .HasColumnName($"{columnPrefix}_Description")
                .HasMaxLength(DescriptionLength)
                .IsRequired();
            row.HasData(Enum.GetValues<TEnum>().Select(value => new EnumerationRow<TEnum>(value)));
        });
        return modelBuilder;
    }
}
