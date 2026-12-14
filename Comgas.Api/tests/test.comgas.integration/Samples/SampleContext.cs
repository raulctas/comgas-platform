using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Infrastructure.Persistence.Enumerations;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Integration.Tests.Samples;

/// <summary>Contexto solo para tests: prueba las clases base de persistencia sin depender de los agregados de Comgas.</summary>
internal sealed class SampleContext(DbContextOptions<SampleContext> options) : ComgasDbContextBase(options)
{
    public DbSet<SampleOrder> SampleOrders => Set<SampleOrder>();

    public DbSet<SampleCustomer> SampleCustomers => Set<SampleCustomer>();

    public DbSet<SampleSetting> SampleSettings => Set<SampleSetting>();

    public DbSet<SampleNote> SampleNotes => Set<SampleNote>();

    protected override void ConfigureModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasEnumerationTable<SampleColor>();

        modelBuilder.Entity<SampleOrder>(order =>
        {
            order.Property(entity => entity.Code).HasMaxLength(20);
            order.Property(entity => entity.Title).HasColumnName("Order_Title").HasMaxLength(100);
            order.Property(entity => entity.Country).IsCountry();
            order.Property(entity => entity.DepositAmount).IsAmount();
            order.Property(entity => entity.DepositCurrency).IsCurrency();
            order.Property(entity => entity.WeightKilograms).IsWeight();
            order.Property(entity => entity.TareWeightKilograms).IsWeight();
            order.ComplexProperty(entity => entity.Price, price =>
            {
                price.Property(value => value.Amount).IsAmount();
                price.Property(value => value.Currency).IsCurrency();
            });
            order.HasActiveUniqueIndex(entity => entity.Code);
            order.HasIndex(entity => entity.Title).HasDatabaseName("IDX_Custom_Title");
            order.HasIndex(entity => entity.ShippedAt);
            order.HasMany(entity => entity.Lines).WithOne().HasForeignKey(line => line.SampleOrderId);
            order.HasOne<SampleCustomer>().WithMany().HasForeignKey(entity => entity.CustomerId);
            order.HasOne<SampleCustomer>().WithMany().HasForeignKey(entity => entity.ReferrerId);
            order.HasOne<SampleSetting>().WithMany().HasForeignKey(entity => entity.SettingKey);
        });

        modelBuilder.Entity<SampleLine>(line => line.Property(entity => entity.Product).HasMaxLength(50));

        modelBuilder.Entity<SampleCustomer>(customer =>
        {
            customer.ToTable("Clients");
            customer.HasActiveUniqueIndex(entity => entity.Id, entity => entity.Name);
        });

        modelBuilder.Entity<SampleSetting>(setting =>
        {
            setting.HasKey(entity => entity.Key);
            setting.Property(entity => entity.Key).HasMaxLength(50);
        });

        modelBuilder.Entity<SampleNote>(note =>
        {
            note.HasQueryFilter(entity => !entity.Deleted && entity.Text != "hidden");
            note.HasDiscriminator<string>("NoteKind").HasValue<SampleNote>("Note").HasValue<SampleUrgentNote>("Urgent");
        });
    }
}
