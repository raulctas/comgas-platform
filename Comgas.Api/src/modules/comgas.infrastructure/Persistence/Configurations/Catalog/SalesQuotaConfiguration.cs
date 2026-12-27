using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;
using Comgas.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Comgas.Infrastructure.Persistence.Configurations.Catalog;

internal sealed class SalesQuotaConfiguration : IEntityTypeConfiguration<SalesQuota>
{
    public void Configure(EntityTypeBuilder<SalesQuota> builder)
    {
        builder.HasOne<PickupPoint>().WithMany().HasForeignKey(quota => quota.PickupPointId);
        builder.HasOne<Product>().WithMany().HasForeignKey(quota => quota.ProductId);
        builder.HasActiveUniqueIndex(quota => quota.PickupPointId, quota => quota.ProductId).HasDatabaseName("UK_SalesQuotas_ID_Pickup_Point_ID_Product");
        builder.HasMany(quota => quota.Changes).WithOne().HasForeignKey(change => change.SalesQuotaId);
        builder.Navigation(quota => quota.Changes).HasField("_changes").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class SalesQuotaChangeConfiguration : IEntityTypeConfiguration<SalesQuotaChange>
{
    public void Configure(EntityTypeBuilder<SalesQuotaChange> builder)
    {
        builder.Property(change => change.Id).ValueGeneratedNever();
        builder.HasIndex(change => change.CreatedAt);
    }
}
