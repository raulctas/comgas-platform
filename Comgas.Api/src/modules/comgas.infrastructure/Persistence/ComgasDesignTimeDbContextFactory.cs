using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Comgas.Infrastructure.Persistence;

/// <summary>
/// Para dotnet ef (migraciones). Toma la cadena de conexión de COMGAS_CONNECTION_STRING o la de desarrollo local; para
/// generar una migración no hace falta conectarse, porque la versión del servidor es fija.
/// </summary>
public sealed class ComgasDesignTimeDbContextFactory : IDesignTimeDbContextFactory<ComgasDbContext>
{
    public const string ConnectionStringVariable = "COMGAS_CONNECTION_STRING";

    public const string LocalConnectionString = "Server=localhost;Port=3306;Database=comgas;User=comgas;Password=comgas";

    public ComgasDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionStringVariable) ?? LocalConnectionString;
        var options = new DbContextOptionsBuilder<ComgasDbContext>();
        options.UseComgasMySql(connectionString);
        return new ComgasDbContext(options.Options);
    }
}
