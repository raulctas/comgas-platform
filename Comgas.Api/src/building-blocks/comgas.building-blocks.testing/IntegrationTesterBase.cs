using System.Data.Common;
using Testcontainers.MySql;

namespace Comgas.BuildingBlocks.Testing;

/// <summary>
/// Base de los tests de integración: un MySQL 8.4 en Testcontainers para todo el ensamblado de tests. Cada grupo de
/// tests usa su propia base de datos dentro de ese servidor. El ensamblado llama a StartDatabaseAsync en su
/// [AssemblyInitialize] y a StopDatabaseAsync en su [AssemblyCleanup].
/// </summary>
public abstract class IntegrationTesterBase : IDisposable
{
    /// <summary>La misma versión que en el VPS.</summary>
    public const string MySqlImage = "mysql:8.4";

    private static MySqlContainer? _container;

    private readonly CancellationTokenSource _cancellationTokenSource = new(TimeSpan.FromMinutes(2));

    /// <summary>Un token real con límite de tiempo, para que un test colgado no bloquee la CI.</summary>
    protected CancellationToken CancellationToken => _cancellationTokenSource.Token;

    private static MySqlContainer Container =>
        _container ?? throw new InvalidOperationException("Call IntegrationTesterBase.StartDatabaseAsync from [AssemblyInitialize] first.");

    public static async Task StartDatabaseAsync()
    {
        _container = new MySqlBuilder()
            .WithImage(MySqlImage)
            .WithUsername("root")
            .WithPassword("comgas-tests")
            .WithDatabase("comgas")
            .Build();
        await _container.StartAsync();
    }

    public static async Task StopDatabaseAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
            _container = null;
        }
    }

    /// <summary>Cadena de conexión a una base de datos del servidor de tests (EF Core la crea si no existe).</summary>
    protected static string ConnectionString(string database)
    {
        var builder = new DbConnectionStringBuilder { ConnectionString = Container.GetConnectionString() };
        builder["Database"] = database;
        return builder.ConnectionString;
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _cancellationTokenSource.Dispose();
        }
    }
}
