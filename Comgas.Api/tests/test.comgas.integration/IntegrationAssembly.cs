using Comgas.BuildingBlocks.Testing;

[assembly: DoNotParallelize]

namespace Comgas.Integration.Tests;

/// <summary>Un MySQL 8.4 para todo el ensamblado: se arranca una vez y se para al final.</summary>
[TestClass]
public sealed class IntegrationAssembly
{
    [AssemblyInitialize]
    public static Task StartDatabase(TestContext context) => IntegrationTesterBase.StartDatabaseAsync();

    [AssemblyCleanup]
    public static Task StopDatabase() => IntegrationTesterBase.StopDatabaseAsync();
}
