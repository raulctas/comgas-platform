using System.Linq.Expressions;
using Comgas.BuildingBlocks.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Comgas.BuildingBlocks.Infrastructure.Persistence;

public static class ModelBuilderExtensions
{
    /// <summary>Columna generada que vale 1 si el registro no está borrado y NULL si lo está.</summary>
    public const string ActiveUniqueMarker = nameof(ActiveUniqueMarker);

    /// <summary>
    /// Índice único que ignora lo borrado. MySQL no tiene índices filtrados: el índice incluye Active_Unique_Marker, que
    /// es NULL en los borrados, y MySQL admite varios NULL en un índice único. Así, borrar un registro permite crear otro igual.
    /// </summary>
    public static IndexBuilder<TEntity> HasActiveUniqueIndex<TEntity>(
        this EntityTypeBuilder<TEntity> builder,
        params Expression<Func<TEntity, object?>>[] columns)
        where TEntity : class, IAuditableEntity
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(columns);
        if (columns.Length == 0)
        {
            throw new ArgumentException("An active unique index needs at least one column.", nameof(columns));
        }

        builder.Property<byte?>(ActiveUniqueMarker)
            .HasColumnType("tinyint")
            .HasComputedColumnSql("IF(`Deleted` = 0, 1, NULL)", stored: true);
        return builder.HasIndex([.. columns.Select(PropertyName), ActiveUniqueMarker]).IsUnique();
    }

    /// <summary>Importe: DECIMAL(18,2). Siempre va con su divisa (DIN-05).</summary>
    public static PropertyBuilder<decimal> IsAmount(this PropertyBuilder<decimal> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.HasPrecision(18, 2);
    }

    /// <summary>Importe dentro de un tipo complejo (por ejemplo, Money): DECIMAL(18,2).</summary>
    public static ComplexTypePropertyBuilder<decimal> IsAmount(this ComplexTypePropertyBuilder<decimal> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.HasPrecision(18, 2);
    }

    /// <summary>Divisa dentro de un tipo complejo (por ejemplo, Money): CHAR(3).</summary>
    public static ComplexTypePropertyBuilder<string> IsCurrency(this ComplexTypePropertyBuilder<string> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.HasMaxLength(3).IsFixedLength();
    }

    /// <summary>Peso en kilogramos: DECIMAL(8,3).</summary>
    public static PropertyBuilder<decimal> IsWeight(this PropertyBuilder<decimal> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.HasPrecision(8, 3);
    }

    /// <summary>Peso en kilogramos que puede faltar: DECIMAL(8,3).</summary>
    public static PropertyBuilder<decimal?> IsWeight(this PropertyBuilder<decimal?> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.HasPrecision(8, 3);
    }

    /// <summary>Divisa ISO 4217: CHAR(3).</summary>
    public static PropertyBuilder<string> IsCurrency(this PropertyBuilder<string> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.HasMaxLength(3).IsFixedLength();
    }

    /// <summary>País ISO 3166-1: CHAR(2).</summary>
    public static PropertyBuilder<string> IsCountry(this PropertyBuilder<string> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.HasMaxLength(2).IsFixedLength();
    }

    private static string PropertyName<TEntity>(Expression<Func<TEntity, object?>> column) =>
        column.Body switch
        {
            MemberExpression member => member.Member.Name,
            UnaryExpression { Operand: MemberExpression member } => member.Member.Name,
            _ => throw new ArgumentException($"'{column}' is not a property access such as entity => entity.Code.", nameof(column)),
        };
}
