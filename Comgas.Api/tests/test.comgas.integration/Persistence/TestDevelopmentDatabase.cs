using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain.PickupPoints;
using Comgas.Infrastructure.DependencyInjection;
using Comgas.Infrastructure.Persistence;
using Comgas.Infrastructure.Persistence.Development;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;

namespace Comgas.Integration.Tests.Persistence;

/// <summary>Migraciones y datos de desarrollo al arrancar la API en local (F2-04).</summary>
[TestClass]
public sealed class TestDevelopmentDatabase : IntegrationTesterBase
{
    [TestMethod]
    public async Task StartMigratesAndLoadsTheDevelopmentDataInOrder()
    {
        var loaded = new List<string>();
        await using var provider = await Provider("comgas_development_all", migrate: true, load: true, loaded);

        await Initializer(provider).StartAsync(CancellationToken);
        await Initializer(provider).StopAsync(CancellationToken);

        Assert.AreEqual(40, await TableCount("comgas_development_all"));
        CollectionAssert.AreEqual(new[] { nameof(FirstData), nameof(SecondData) }, loaded);
        Assert.AreEqual(11, await PickupPointCount("comgas_development_all"));
        Assert.AreEqual(1, await Count("comgas_development_all", "SELECT COUNT(*) AS Value FROM Users WHERE Email = 'admin@comgas.example' AND ID_Account_Role = 3"));
        Assert.AreEqual(1, await Count("comgas_development_all", "SELECT COUNT(*) AS Value FROM OutboxEmails WHERE Recipient_Email = 'admin@comgas.example'"));
        const string Customer = "SELECT COUNT(*) AS Value FROM Users WHERE Email = 'cliente@example.com' AND ID_Account_Role = 1 AND Is_Email_Confirmed = 1";
        const string Owned = "SELECT COUNT(*) AS Value FROM Contracts c JOIN Users u ON u.ID_User = c.ID_User_Owner WHERE u.Email = 'cliente@example.com'";
        Assert.AreEqual(1, await Count("comgas_development_all", Customer));
        Assert.AreEqual(1, await Count("comgas_development_all", Owned));

        const string Contacts = "SELECT COUNT(*) AS Value FROM Contacts c JOIN Users u ON u.ID_User = c.ID_User_Owner WHERE u.Email = 'cliente@example.com'";
        Assert.AreEqual(2, await Count("comgas_development_all", Contacts));

        // Cargarlo otra vez no duplica nada.
        await using (var scope = provider.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetServices<IDevelopmentData>().OfType<DevelopmentCustomer>().Single().LoadAsync(CancellationToken);
        }

        Assert.AreEqual(1, await Count("comgas_development_all", Customer));
        Assert.AreEqual(1, await Count("comgas_development_all", Owned));
        Assert.AreEqual(2, await Count("comgas_development_all", Contacts));
    }

    [TestMethod]
    public async Task StartOnlyMigratesWithoutDevelopmentData()
    {
        var loaded = new List<string>();
        await using var provider = await Provider("comgas_development_schema", migrate: true, load: false, loaded);

        await Initializer(provider).StartAsync(CancellationToken);

        Assert.AreEqual(40, await TableCount("comgas_development_schema"));
        Assert.AreEqual(0, loaded.Count);
    }

    [TestMethod]
    public async Task StartDoesNothingWhenMigrationsAreOff()
    {
        var loaded = new List<string>();
        await using var provider = await Provider("comgas_development_off", migrate: false, load: true, loaded);

        await Initializer(provider).StartAsync(CancellationToken);

        Assert.AreEqual(0, await TableCount("comgas_development_off"));
        Assert.AreEqual(0, loaded.Count);
    }

    [TestMethod]
    public void RegistrationRejectsNullArguments()
    {
        var configuration = new ConfigurationBuilder().Build();

        Assert.ThrowsException<ArgumentNullException>(() => ((IServiceCollection)null!).AddComgasDevelopmentDatabase(configuration));
        Assert.ThrowsException<ArgumentNullException>(() => new ServiceCollection().AddComgasDevelopmentDatabase(null!));
        Assert.ThrowsException<ArgumentNullException>(() => ((IServiceCollection)null!).AddDevelopmentData<FirstData>());
    }

    private async Task<ServiceProvider> Provider(string database, bool migrate, bool load, List<string> loaded)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Comgas"] = ConnectionString(database),
                ["DevelopmentDatabase:MigrateOnStartup"] = migrate.ToString(),
                ["DevelopmentDatabase:LoadDevelopmentData"] = load.ToString(),
                ["Seed:AdministratorEmail"] = " Admin@Comgas.Example ",
            })
            .Build();
        var services = new ServiceCollection()
            .AddLogging()
            .AddComgasPersistence(configuration)
            .AddComgasAccounts(configuration)
            .AddComgasDevelopmentDatabase(configuration)
            .AddDevelopmentData<FirstData>()
            .AddDevelopmentData<SecondData>();
        services.AddSingleton(loaded);
        services.AddSingleton(Mock.Of<IUserContextProvider>());
        services.AddSingleton(Mock.Of<IDomainEventDispatcher>());
        var provider = services.BuildServiceProvider();

        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ComgasDbContext>().Database.EnsureDeletedAsync(CancellationToken);
        return provider;
    }

    private static DevelopmentDatabaseInitializer Initializer(IServiceProvider provider) =>
        provider.GetServices<IHostedService>().OfType<DevelopmentDatabaseInitializer>().Single();

    private async Task<int> TableCount(string database)
    {
        var options = new DbContextOptionsBuilder<ComgasDbContext>();
        options.UseComgasMySql(ConnectionString("information_schema"));
        await using var schema = new ComgasDbContext(options.Options);
        return await schema.Database
            .SqlQuery<int>($"SELECT COUNT(*) AS Value FROM information_schema.TABLES WHERE TABLE_SCHEMA = {database}")
            .SingleAsync(CancellationToken);
    }

    private async Task<int> Count(string database, string sql)
    {
        var options = new DbContextOptionsBuilder<ComgasDbContext>();
        options.UseComgasMySql(ConnectionString(database));
        await using var context = new ComgasDbContext(options.Options);
        return await context.Database.SqlQueryRaw<int>(sql).SingleAsync(CancellationToken);
    }

    private async Task<int> PickupPointCount(string database)
    {
        var options = new DbContextOptionsBuilder<ComgasDbContext>();
        options.UseComgasMySql(ConnectionString(database));
        await using var context = new ComgasDbContext(options.Options);
        return await context.Set<PickupPoint>().CountAsync(CancellationToken);
    }

    private sealed class FirstData(List<string> loaded) : IDevelopmentData
    {
        public Task LoadAsync(CancellationToken cancellationToken)
        {
            loaded.Add(nameof(FirstData));
            return Task.CompletedTask;
        }
    }

    private sealed class SecondData(List<string> loaded) : IDevelopmentData
    {
        public Task LoadAsync(CancellationToken cancellationToken)
        {
            loaded.Add(nameof(SecondData));
            return Task.CompletedTask;
        }
    }
}
