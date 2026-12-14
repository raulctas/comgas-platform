using Microsoft.EntityFrameworkCore;

namespace Comgas.Integration.Tests.Samples;

/// <summary>El esquema que generan las convenciones, leído de information_schema.</summary>
[TestClass]
public sealed class TestPersistenceConventions : SampleTesterBase
{
    [TestMethod]
    public async Task TablesArePluralAndKeepExplicitNames()
    {
        await using var context = NewContext();

        var tables = await context.Database
            .SqlQuery<string>($"SELECT TABLE_NAME AS Value FROM information_schema.TABLES WHERE TABLE_SCHEMA = 'comgas_samples'")
            .ToListAsync(CancellationToken);

        CollectionAssert.AreEquivalent(
            new[] { "SampleOrders", "SampleLines", "Clients", "SampleSettings", "SampleNotes", "SampleColors" },
            tables);
    }

    [TestMethod]
    public async Task ColumnsArePascalSnakeWithTheirTypes()
    {
        await using var context = NewContext();

        var columns = await context.Database
            .SqlQuery<string>($"SELECT CONCAT(COLUMN_NAME, ' ', COLUMN_TYPE) AS Value FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = 'comgas_samples' AND TABLE_NAME = 'SampleOrders'")
            .ToListAsync(CancellationToken);

        CollectionAssert.AreEquivalent(
            new[]
            {
                "ID_Sample_Order binary(16)",
                "Code varchar(20)",
                "Order_Title varchar(100)",
                "Country char(2)",
                "Deposit_Amount decimal(18,2)",
                "Deposit_Currency char(3)",
                "Weight_Kilograms decimal(8,3)",
                "Tare_Weight_Kilograms decimal(8,3)",
                "Shipped_At datetime(6)",
                "ID_Customer binary(16)",
                "ID_Referrer binary(16)",
                "Setting_Key varchar(255)",
                "Row_Version int",
                "Price_Amount decimal(18,2)",
                "Price_Currency char(3)",
                "Created_At datetime(6)",
                "Created_By binary(16)",
                "Updated_At datetime(6)",
                "Updated_By binary(16)",
                "Deleted tinyint(1)",
                "Deleted_At datetime(6)",
                "Deleted_By binary(16)",
                "Active_Unique_Marker tinyint",
            },
            columns);
    }

    [TestMethod]
    public async Task DerivedTypesShareTheTableWithAPascalSnakeDiscriminator()
    {
        await using var context = NewContext();

        var columns = await context.Database
            .SqlQuery<string>($"SELECT COLUMN_NAME AS Value FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = 'comgas_samples' AND TABLE_NAME = 'SampleNotes'")
            .ToListAsync(CancellationToken);

        CollectionAssert.Contains(columns, "Note_Kind");
        CollectionAssert.Contains(columns, "ID_Sample_Note");
    }

    [TestMethod]
    public async Task ForeignKeysAreNamedAndNeverCascade()
    {
        await using var context = NewContext();

        var foreignKeys = await context.Database
            .SqlQuery<string>($"SELECT CONCAT(CONSTRAINT_NAME, ' ', DELETE_RULE) AS Value FROM information_schema.REFERENTIAL_CONSTRAINTS WHERE CONSTRAINT_SCHEMA = 'comgas_samples'")
            .ToListAsync(CancellationToken);

        CollectionAssert.AreEquivalent(
            new[]
            {
                "FK_SampleOrders_Clients NO ACTION",
                "FK_SampleOrders_Clients_ID_Referrer NO ACTION",
                "FK_SampleOrders_SampleSettings NO ACTION",
                "FK_SampleLines_SampleOrders NO ACTION",
            },
            foreignKeys);
    }

    [TestMethod]
    public async Task IndexesAreNamedUniqueOrNot()
    {
        await using var context = NewContext();

        var indexes = await context.Database
            .SqlQuery<string>($"SELECT DISTINCT CONCAT(INDEX_NAME, ' ', NON_UNIQUE) AS Value FROM information_schema.STATISTICS WHERE TABLE_SCHEMA = 'comgas_samples' AND TABLE_NAME = 'SampleOrders' AND INDEX_NAME <> 'PRIMARY'")
            .ToListAsync(CancellationToken);

        CollectionAssert.AreEquivalent(
            new[]
            {
                "UK_SampleOrders_Code_Active_Unique_Marker 0",
                "IDX_Custom_Title 1",
                "IDX_SampleOrders_Shipped_At 1",
                "IDX_SampleOrders_ID_Customer 1",
                "IDX_SampleOrders_ID_Referrer 1",
                "IDX_SampleOrders_Setting_Key 1",
            },
            indexes);
    }

    [TestMethod]
    public async Task EnumerationTablesAreSeededFromTheEnum()
    {
        await using var context = NewContext();

        var rows = await context.Database
            .SqlQuery<string>($"SELECT CONCAT(ID_Sample_Color, ' ', Sample_Color_Code, ' ', Sample_Color_Description) AS Value FROM SampleColors ORDER BY ID_Sample_Color")
            .ToListAsync(CancellationToken);

        CollectionAssert.AreEqual(new[] { "1 Red Red", "2 LightBlue Light blue" }, rows);
    }
}
