using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace Comgas.Infrastructure.Persistence;

/// <summary>Cómo se conecta EF Core a MySQL, igual en la API, el worker, las herramientas y los tests.</summary>
public static class ComgasDatabase
{
    public const string ConnectionStringName = "Comgas";

    /// <summary>
    /// Versión fija del servidor, para no tener que conectarse al generar migraciones. Es la LTS que se instala en el VPS.
    /// </summary>
    public static readonly ServerVersion ServerVersion = new MySqlServerVersion(new Version(8, 4, 0));

    /// <summary>
    /// Los Guid se guardan en BINARY(16) en el orden de su texto (Binary16), que conserva el orden de los Guid v7:
    /// la marca de tiempo va delante y MySQL compara desde el primer byte.
    /// </summary>
    public static DbContextOptionsBuilder UseComgasMySql(this DbContextOptionsBuilder builder, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var connection = new MySqlConnectionStringBuilder(connectionString) { GuidFormat = MySqlGuidFormat.Binary16 };
        return builder.UseMySql(connection.ConnectionString, ServerVersion);
    }
}
