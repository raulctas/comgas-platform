using System.Text.RegularExpressions;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Infrastructure.Persistence.Enumerations;
using Comgas.BuildingBlocks.Infrastructure.Time;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain.Orders;
using Comgas.Infrastructure.DependencyInjection;
using Comgas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Comgas.Integration.Tests.Persistence;

/// <summary>La base de datos real de Comgas: migraciones, enumerados, convenciones y registro.</summary>
[TestClass]
public sealed partial class TestComgasDatabase : IntegrationTesterBase
{
    [TestMethod]
    public async Task MigrationsCreateTheEnumerationTablesAndCanBeReverted()
    {
        await using var context = NewContext("comgas_migrations");
        await context.Database.EnsureDeletedAsync(CancellationToken);

        await context.Database.MigrateAsync(CancellationToken);
        var statuses = await context.Database
            .SqlQuery<string>($"SELECT Order_Status_Code AS Value FROM OrderStatuses ORDER BY ID_Order_Status")
            .ToListAsync(CancellationToken);
        await context.GetService<IMigrator>().MigrateAsync(Migration.InitialDatabase, CancellationToken);
        var tablesAfterRevert = await Tables(context, "comgas_migrations");
        await context.Database.MigrateAsync(CancellationToken);

        CollectionAssert.AreEqual(Enum.GetNames<OrderStatus>(), statuses);
        CollectionAssert.AreEqual(new[] { "__EFMigrationsHistory" }, tablesAfterRevert);
        Assert.AreEqual(19, (await Tables(context, "comgas_migrations")).Count);
    }

    [TestMethod]
    public async Task DuplicateKeysBecomeDuplicateEntryErrors()
    {
        await using var context = NewContext("comgas_duplicates");
        await context.Database.EnsureDeletedAsync(CancellationToken);
        await context.Database.MigrateAsync(CancellationToken);
        context.Add(new EnumerationRow<OrderStatus>(OrderStatus.Placed));
        var unitOfWork = new UnitOfWork(context, Mock.Of<IDateTimeProvider>(), Mock.Of<IUserContextProvider>(), Mock.Of<IDomainEventDispatcher>());

        var exception = await Assert.ThrowsExceptionAsync<DuplicateEntryException>(() => unitOfWork.CommitAsync(CancellationToken));

        Assert.AreEqual("EnumerationRow`1", exception.EntityName);
    }

    [TestMethod]
    public void OtherDatabaseErrorsAreNotDuplicates()
    {
        using var context = NewContext("comgas_model");

        Assert.IsFalse(context.IsDuplicateKey(new DbUpdateException("Data too long for column.")));
    }

    [TestMethod]
    public void ModelHasNoChangesWithoutMigration()
    {
        using var context = NewContext("comgas_model");

        Assert.IsFalse(context.Database.HasPendingModelChanges(), "Add a migration: the model changed since the last one.");
    }

    [TestMethod]
    public void EveryEnumerationTableIsSeededWithAllItsValues()
    {
        using var context = NewContext("comgas_model");

        var enumerationTypes = context.GetService<IDesignTimeModel>().Model.GetEntityTypes()
            .Where(type => type.ClrType.IsGenericType && type.ClrType.GetGenericTypeDefinition() == typeof(EnumerationRow<>))
            .ToList();

        Assert.AreEqual(18, enumerationTypes.Count);
        foreach (var type in enumerationTypes)
        {
            var values = Enum.GetValues(type.ClrType.GetGenericArguments()[0]);
            Assert.AreEqual(values.Length, type.GetSeedData().Count(), $"{type.GetTableName()} is missing values.");
        }
    }

    [TestMethod]
    public void EveryNameFollowsTheConventionsAndFitsInMySql()
    {
        using var context = NewContext("comgas_model");

        foreach (var type in context.Model.GetEntityTypes())
        {
            var table = type.GetTableName()!;
            Assert.IsTrue(TableName().IsMatch(table), $"Table {table}");
            foreach (var property in type.GetProperties())
            {
                var column = property.GetColumnName();
                Assert.IsTrue(ColumnName().IsMatch(column), $"Column {table}.{column}");
                Assert.IsTrue(column.Length <= DatabaseNames.MaxIdentifierLength, $"Column {table}.{column}");
            }
        }
    }

    [TestMethod]
    public void DesignTimeFactoryUsesTheEnvironmentOrTheLocalDatabase()
    {
        var factory = new ComgasDesignTimeDbContextFactory();
        var previous = Environment.GetEnvironmentVariable(ComgasDesignTimeDbContextFactory.ConnectionStringVariable);
        try
        {
            Environment.SetEnvironmentVariable(ComgasDesignTimeDbContextFactory.ConnectionStringVariable, null);
            using var local = factory.CreateDbContext([]);
            Environment.SetEnvironmentVariable(ComgasDesignTimeDbContextFactory.ConnectionStringVariable, ConnectionString("comgas_design"));
            using var configured = factory.CreateDbContext([]);

            StringAssert.Contains(local.Database.GetConnectionString(), "Database=comgas");
            StringAssert.Contains(configured.Database.GetConnectionString(), "comgas_design");
        }
        finally
        {
            Environment.SetEnvironmentVariable(ComgasDesignTimeDbContextFactory.ConnectionStringVariable, previous);
        }
    }

    [TestMethod]
    public async Task AddComgasPersistenceRegistersTheDatabaseAndTheUnitOfWork()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Comgas"] = ConnectionString("comgas_registration") })
            .Build();
        var services = new ServiceCollection().AddLogging().AddComgasPersistence(configuration);
        services.AddSingleton(Mock.Of<IDomainEventDispatcher>());
        services.AddSingleton(Mock.Of<IUserContextProvider>());
        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        await using var scope = provider.CreateAsyncScope();

        Assert.IsInstanceOfType<UnitOfWork>(scope.ServiceProvider.GetRequiredService<IUnitOfWork>());
        Assert.AreSame(scope.ServiceProvider.GetRequiredService<ComgasDbContext>(), scope.ServiceProvider.GetRequiredService<ComgasDbContextBase>());
        Assert.IsInstanceOfType<SystemDateTimeProvider>(scope.ServiceProvider.GetRequiredService<IDateTimeProvider>());
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow(" ")]
    public void AddComgasPersistenceRequiresAConnectionString(string? connectionString)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Comgas"] = connectionString })
            .Build();

        var exception = Assert.ThrowsException<InvalidOperationException>(() => new ServiceCollection().AddComgasPersistence(configuration));

        StringAssert.Contains(exception.Message, "ConnectionStrings:Comgas");
    }

    [TestMethod]
    public void AddComgasPersistenceRejectsNullArguments()
    {
        var configuration = new ConfigurationBuilder().Build();

        Assert.ThrowsException<ArgumentNullException>(() => ((IServiceCollection)null!).AddComgasPersistence(configuration));
        Assert.ThrowsException<ArgumentNullException>(() => new ServiceCollection().AddComgasPersistence(null!));
    }

    private static ComgasDbContext NewContext(string database)
    {
        var options = new DbContextOptionsBuilder<ComgasDbContext>();
        options.UseComgasMySql(ConnectionString(database));
        return new ComgasDbContext(options.Options);
    }

    private async Task<List<string>> Tables(ComgasDbContext context, string database) =>
        await context.Database
            .SqlQuery<string>($"SELECT TABLE_NAME AS Value FROM information_schema.TABLES WHERE TABLE_SCHEMA = {database}")
            .ToListAsync(CancellationToken);

    [GeneratedRegex("^[A-Z][A-Za-z]*$")]
    private static partial Regex TableName();

    [GeneratedRegex("^[A-Z][A-Za-z0-9]*(_[A-Z0-9][A-Za-z0-9]*)*$")]
    private static partial Regex ColumnName();
}
