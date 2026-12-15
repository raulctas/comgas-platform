using Comgas.BuildingBlocks.Testing;
using Comgas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Host.Tests;

/// <summary>Un MySQL 8.4 con la base de datos de Comgas migrada, para los tests de la API.</summary>
[TestClass]
public sealed class HostAssembly
{
    [AssemblyInitialize]
    public static async Task StartDatabase(TestContext context)
    {
        await IntegrationTesterBase.StartDatabaseAsync();
        var options = new DbContextOptionsBuilder<ComgasDbContext>();
        options.UseComgasMySql(HostDatabase.Value);
        await using var database = new ComgasDbContext(options.Options);
        await database.Database.MigrateAsync();
    }

    [AssemblyCleanup]
    public static Task StopDatabase() => IntegrationTesterBase.StopDatabaseAsync();
}

/// <summary>Bases de datos del servidor de tests: comgas_host, ya migrada, u otra con el nombre que se pida.</summary>
internal sealed class HostDatabase : IntegrationTesterBase
{
    public static string Value => ConnectionString("comgas_host");

    public static string For(string database) => ConnectionString(database);
}
