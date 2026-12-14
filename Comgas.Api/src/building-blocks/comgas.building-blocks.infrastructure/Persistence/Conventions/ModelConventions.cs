using System.Linq.Expressions;
using Comgas.BuildingBlocks.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Comgas.BuildingBlocks.Infrastructure.Persistence.Conventions;

/// <summary>
/// Convenciones del modelo de datos (BD-02, BD-07, BD-11, BD-16 a BD-18, BD-22). Lo configurado de forma explícita
/// (ToTable, HasColumnName, HasDatabaseName, HasQueryFilter) se respeta.
/// </summary>
internal static class ModelConventions
{
    public static void Apply(IMutableModel model)
    {
        var entityTypes = model.GetEntityTypes().ToList();
        foreach (var entityType in entityTypes)
        {
            NameTable(entityType);
            NameColumns(entityType);
        }

        foreach (var entityType in entityTypes)
        {
            NameKeysAndForeignKeys(entityType);
            NameIndexes(entityType);
            ApplySoftDeleteFilter(entityType);
            ApplyRowVersion(entityType);
        }
    }

    /// <summary>Tablas en plural, igual que su DbSet: OrderLine → OrderLines. Los tipos derivados comparten la tabla de su base.</summary>
    private static void NameTable(IMutableEntityType entityType)
    {
        if (entityType.BaseType is null && IsConvention(((IConventionEntityType)entityType).GetTableNameConfigurationSource()))
        {
            entityType.SetTableName(DatabaseNames.Pluralize(entityType.ClrType.Name));
        }
    }

    private static void NameColumns(IMutableEntityType entityType)
    {
        foreach (var property in entityType.GetDeclaredProperties())
        {
            if (IsConvention(((IConventionProperty)property).GetColumnNameConfigurationSource()))
            {
                property.SetColumnName(ColumnName(property));
            }
        }

        foreach (var complexProperty in entityType.GetDeclaredComplexProperties())
        {
            foreach (var property in complexProperty.ComplexType.GetDeclaredProperties())
            {
                if (IsConvention(((IConventionProperty)property).GetColumnNameConfigurationSource()))
                {
                    property.SetColumnName($"{DatabaseNames.PascalSnake(complexProperty.Name)}_{DatabaseNames.PascalSnake(property.Name)}");
                }
            }
        }
    }

    /// <summary>ID_&lt;Entidad&gt; para la clave primaria y la foránea (ID_Order en Orders y en OrderLines); Pascal_Snake para el resto.</summary>
    private static string ColumnName(IMutableProperty property)
    {
        if (property.IsPrimaryKey() && property.Name == nameof(Entity<int>.Id))
        {
            return $"ID_{DatabaseNames.PascalSnake(property.DeclaringType.ClrType.Name)}";
        }

        if (property.IsForeignKey() && property.Name.EndsWith("Id", StringComparison.Ordinal))
        {
            return $"ID_{DatabaseNames.PascalSnake(property.Name[..^2])}";
        }

        return DatabaseNames.PascalSnake(property.Name);
    }

    /// <summary>PK_&lt;Tabla&gt; y FK_&lt;Tabla&gt;_&lt;Tabla referenciada&gt;, sin cascada: nunca se borra una fila.</summary>
    private static void NameKeysAndForeignKeys(IMutableEntityType entityType)
    {
        var table = entityType.GetTableName()!;
        foreach (var primaryKey in entityType.GetDeclaredKeys().Where(key => key.IsPrimaryKey()))
        {
            primaryKey.SetName($"PK_{table}");
        }

        var usedNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var foreignKey in entityType.GetDeclaredForeignKeys())
        {
            var name = $"FK_{table}_{foreignKey.PrincipalEntityType.GetTableName()}";
            if (!usedNames.Add(name))
            {
                name = $"{name}_{ColumnList(foreignKey.Properties)}";
                usedNames.Add(name);
            }

            foreignKey.SetConstraintName(CheckLength(name));
            foreignKey.DeleteBehavior = DeleteBehavior.NoAction;
        }
    }

    /// <summary>UK_&lt;Tabla&gt;_&lt;Columnas&gt; para los únicos e IDX_&lt;Tabla&gt;_&lt;Columnas&gt; para el resto.</summary>
    private static void NameIndexes(IMutableEntityType entityType)
    {
        var table = entityType.GetTableName()!;
        foreach (var index in entityType.GetDeclaredIndexes())
        {
            if (IsConvention(((IConventionIndex)index).GetDatabaseNameConfigurationSource()))
            {
                var prefix = index.IsUnique ? "UK" : "IDX";
                index.SetDatabaseName(CheckLength($"{prefix}_{table}_{ColumnList(index.Properties)}"));
            }
        }
    }

    /// <summary>Lo borrado no aparece en ninguna consulta (filtro global), salvo con IgnoreQueryFilters().</summary>
    private static void ApplySoftDeleteFilter(IMutableEntityType entityType)
    {
        if (entityType.BaseType is null &&
            typeof(IAuditableEntity).IsAssignableFrom(entityType.ClrType) &&
            entityType.GetQueryFilter() is null)
        {
            var entity = Expression.Parameter(entityType.ClrType, "entity");
            var notDeleted = Expression.Not(Expression.Property(entity, nameof(IAuditableEntity.Deleted)));
            entityType.SetQueryFilter(Expression.Lambda(notDeleted, entity));
        }
    }

    private static void ApplyRowVersion(IMutableEntityType entityType)
    {
        if (typeof(IHasRowVersion).IsAssignableFrom(entityType.ClrType))
        {
            entityType.FindProperty(nameof(IHasRowVersion.RowVersion))!.IsConcurrencyToken = true;
        }
    }

    private static string ColumnList(IEnumerable<IMutableProperty> properties) =>
        string.Join('_', properties.Select(property => property.GetColumnName()));

    private static string CheckLength(string name) =>
        name.Length <= DatabaseNames.MaxIdentifierLength
            ? name
            : throw new InvalidOperationException(
                $"The database name '{name}' is longer than {DatabaseNames.MaxIdentifierLength} characters: give it a shorter name explicitly.");

    private static bool IsConvention(ConfigurationSource? source) => source is null or ConfigurationSource.Convention;
}
