namespace Comgas.Infrastructure.Persistence.Development;

/// <summary>
/// Sección DevelopmentDatabase: solo en desarrollo. La API aplica las migraciones al arrancar y carga los datos de
/// desarrollo. En pruebas y producción las migraciones se aplican en el despliegue.
/// </summary>
public sealed class DevelopmentDatabaseOptions
{
    public const string SectionName = "DevelopmentDatabase";

    public bool MigrateOnStartup { get; set; }

    public bool LoadDevelopmentData { get; set; }
}
