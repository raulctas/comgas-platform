using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Infrastructure.Persistence.Enumerations;
using Comgas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Comgas.Integration.Tests.Samples;

/// <summary>Errores de configuración que se detectan al construir el modelo, sin base de datos.</summary>
[TestClass]
public sealed class TestModelValidation
{
    [TestMethod]
    public void EnumerationTablesNeedByteEnums()
    {
        var exception = Assert.ThrowsException<ArgumentException>(() => new ModelBuilder().HasEnumerationTable<SampleIntColor>());

        StringAssert.StartsWith(exception.Message, "SampleIntColor must be a byte enum");
    }

    [TestMethod]
    public void ActiveUniqueIndexNeedsPropertyColumns()
    {
        var customer = new ModelBuilder().Entity<SampleCustomer>();

        Assert.ThrowsException<ArgumentException>(() => customer.HasActiveUniqueIndex());
        Assert.ThrowsException<ArgumentException>(() => customer.HasActiveUniqueIndex(entity => entity.Name.ToUpperInvariant()));
        Assert.ThrowsException<ArgumentNullException>(() => customer.HasActiveUniqueIndex(null!));
    }

    [TestMethod]
    public void NamesLongerThanMySqlAllowsAreRejected()
    {
        var options = new DbContextOptionsBuilder<LongNamesContext>();
        options.UseComgasMySql("Server=localhost;Database=long_names");
        using var context = new LongNamesContext(options.Options);

        var exception = Assert.ThrowsException<InvalidOperationException>(() => context.Model);

        StringAssert.Contains(exception.Message, "is longer than 64 characters");
    }

    [TestMethod]
    public void ExtensionsRejectNullBuilders()
    {
        Assert.ThrowsException<ArgumentNullException>(() => ((ModelBuilder)null!).HasEnumerationTable<SampleColor>());
        Assert.ThrowsException<ArgumentNullException>(() => ((EntityTypeBuilder<SampleCustomer>)null!).HasActiveUniqueIndex(entity => entity.Name));
        Assert.ThrowsException<ArgumentNullException>(() => ((PropertyBuilder<decimal>)null!).IsAmount());
        Assert.ThrowsException<ArgumentNullException>(() => ((PropertyBuilder<decimal>)null!).IsWeight());
        Assert.ThrowsException<ArgumentNullException>(() => ((PropertyBuilder<decimal?>)null!).IsWeight());
        Assert.ThrowsException<ArgumentNullException>(() => ((PropertyBuilder<string>)null!).IsCurrency());
        Assert.ThrowsException<ArgumentNullException>(() => ((PropertyBuilder<string>)null!).IsCountry());
        Assert.ThrowsException<ArgumentNullException>(() => ((ComplexTypePropertyBuilder<decimal>)null!).IsAmount());
        Assert.ThrowsException<ArgumentNullException>(() => ((ComplexTypePropertyBuilder<string>)null!).IsCurrency());
        Assert.ThrowsException<ArgumentNullException>(() => ((DbContextOptionsBuilder)null!).UseComgasMySql("Server=localhost"));
    }

    private sealed class LongNamesContext(DbContextOptions<LongNamesContext> options) : ComgasDbContextBase(options)
    {
        protected override void ConfigureModel(ModelBuilder modelBuilder) =>
            modelBuilder.Entity<EntityWithAVeryLongNameForTheIndexCheck>()
                .HasIndex(entity => entity.AnotherQuiteLongPropertyNameForTheIndex);
    }

    private sealed class EntityWithAVeryLongNameForTheIndexCheck
    {
        public int Id { get; set; }

        public int AnotherQuiteLongPropertyNameForTheIndex { get; set; }
    }
}
