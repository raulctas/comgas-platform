using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Infrastructure.Persistence.Enumerations;
using Comgas.Domain.Locations;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Comgas.Infrastructure.Persistence.Configurations.Catalog;

internal sealed class PickupPointConfiguration : IEntityTypeConfiguration<PickupPoint>
{
    public void Configure(EntityTypeBuilder<PickupPoint> builder)
    {
        builder.Property(point => point.Code).HasColumnName("Pickup_Point_Code").HasMaxLength(PickupPoint.CodeMaxLength);
        builder.Property(point => point.Name).HasColumnName("Pickup_Point_Name").HasMaxLength(PickupPoint.NameMaxLength);
        builder.Property(point => point.Address).HasMaxLength(PickupPoint.AddressMaxLength);
        builder.Property(point => point.Directions).HasMaxLength(PickupPoint.DirectionsMaxLength);
        builder.Property(point => point.Phone).HasMaxLength(PickupPoint.PhoneMaxLength);
        builder.Property(point => point.Latitude).HasPrecision(9, 6);
        builder.Property(point => point.Longitude).HasPrecision(9, 6);
        builder.HasOne<Municipality>().WithMany().HasForeignKey(point => point.MunicipalityId);
        builder.HasActiveUniqueIndex(point => point.Code);
        builder.HasIndex(point => new { point.MunicipalityId, point.IsActive });

        builder.HasMany(point => point.OpeningHours).WithOne().HasForeignKey(hours => hours.PickupPointId);
        builder.Navigation(point => point.OpeningHours).HasField("_openingHours").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany<PickupPointProduct>("_availableProducts").WithOne().HasForeignKey(product => product.PickupPointId);
        builder.Ignore(point => point.AvailableProductIds);
    }
}

internal sealed class PickupPointOpeningHourConfiguration : IEntityTypeConfiguration<PickupPointOpeningHour>
{
    public void Configure(EntityTypeBuilder<PickupPointOpeningHour> builder)
    {
        builder.Property(hours => hours.Id).ValueGeneratedNever();
        builder.HasEnumeration(hours => hours.WeekDay);
        builder.Property(hours => hours.OpensAt).HasColumnType("time");
        builder.Property(hours => hours.ClosesAt).HasColumnType("time");
        builder.HasActiveUniqueIndex(hours => hours.PickupPointId, hours => hours.WeekDay).HasDatabaseName("UK_PickupPointOpeningHours_ID_Pickup_Point_ID_Week_Day");
    }
}

internal sealed class PickupPointProductConfiguration : IEntityTypeConfiguration<PickupPointProduct>
{
    public void Configure(EntityTypeBuilder<PickupPointProduct> builder)
    {
        builder.Property(product => product.Id).ValueGeneratedNever();
        builder.HasOne<Product>().WithMany().HasForeignKey(product => product.ProductId);
        builder.HasActiveUniqueIndex(product => product.PickupPointId, product => product.ProductId).HasDatabaseName("UK_PickupPointProducts_ID_Pickup_Point_ID_Product");
    }
}
