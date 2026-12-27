using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Testing;
using Comgas.Infrastructure.Persistence;
using Comgas.Infrastructure.Persistence.Development;
using Comgas.Infrastructure.Persistence.Repositories;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Comgas.Host.Tests;

/// <summary>Un MySQL 8.4 con la base de datos de Comgas migrada, para los tests de la API.</summary>
[TestClass]
public sealed class HostAssembly
{
    [AssemblyInitialize]
    public static async Task StartDatabase(TestContext context)
    {
        await IntegrationTesterBase.StartDatabaseAsync();
        await PrepareDatabase(HostDatabase.Value);
    }

    /// <summary>Crea y migra una base de datos con los datos de arranque.</summary>
    public static async Task PrepareDatabase(string connectionString)
    {
        var options = new DbContextOptionsBuilder<ComgasDbContext>();
        options.UseComgasMySql(connectionString);
        await using var database = new ComgasDbContext(options.Options);
        await database.Database.MigrateAsync();

        // Datos de arranque, una sola vez para todas las clases (en paralelo chocarían).
        var clock = new Mock<IDateTimeProvider>();
        clock.SetupGet(provider => provider.UtcNow).Returns(DateTime.UtcNow);
        var unitOfWork = new UnitOfWork(database, clock.Object, Mock.Of<IUserContextProvider>(), Mock.Of<IDomainEventDispatcher>());
        await new ReferenceDataSeeder(
            unitOfWork,
            new ProductRepository(database),
            new MunicipalityRepository(database),
            new PickupPointRepository(database),
            NullLogger<ReferenceDataSeeder>.Instance).LoadAsync(CancellationToken.None);
        await new DevelopmentSalesQuotas(unitOfWork, new PickupPointRepository(database), new SalesQuotaRepository(database)).LoadAsync(CancellationToken.None);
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
