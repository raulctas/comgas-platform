using Comgas.BuildingBlocks.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;

namespace Comgas.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// DbContext base: aplica las convenciones del modelo de datos después de la configuración de cada módulo, para que
/// ningún nombre, borrado o tipo dependa de que alguien se acuerde de ponerlo.
/// </summary>
public abstract class ComgasDbContextBase(DbContextOptions options) : DbContext(options)
{
    /// <summary>Tipo por defecto de los textos sin longitud configurada, para que nunca acaben en LONGTEXT.</summary>
    public const int DefaultStringLength = 255;

    /// <summary>
    /// Si el error es un índice único violado. Lo implementa el contexto de cada proveedor (MySQL: error 1062); la unidad
    /// de trabajo lo convierte en DuplicateEntryException (409 Duplicated).
    /// </summary>
    public virtual bool IsDuplicateKey(DbUpdateException exception) => false;

    protected sealed override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>().HaveColumnType("datetime(6)");
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcDateTimeConverter>().HaveColumnType("datetime(6)");
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        configurationBuilder.Properties<string>().HaveMaxLength(DefaultStringLength);
    }

    protected sealed override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        ConfigureModel(modelBuilder);
        ModelConventions.Apply(modelBuilder.Model);
    }

    /// <summary>Aquí cada módulo registra sus tablas de enumerados y sus configuraciones.</summary>
    protected abstract void ConfigureModel(ModelBuilder modelBuilder);
}
