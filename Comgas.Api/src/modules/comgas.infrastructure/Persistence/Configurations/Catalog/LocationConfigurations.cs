using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.Domain.Locations;
using Comgas.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Comgas.Infrastructure.Persistence.Configurations.Catalog;

/// <summary>Las fechas de alta de los datos fijos: las de su migración.</summary>
internal static class SeedDates
{
    public static readonly DateTime CreatedAt = new(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc);
}

internal sealed class ProvinceConfiguration : IEntityTypeConfiguration<Province>
{
    public void Configure(EntityTypeBuilder<Province> builder)
    {
        builder.Property(province => province.Name).HasColumnName("Province_Name").HasMaxLength(Province.NameMaxLength);
        builder.HasActiveUniqueIndex(province => province.Name);
        builder.HasData(CubaDivision.Provinces.Select(province => new
        {
            province.Id,
            province.Name,
            IsActive = true,
            Deleted = false,
            SeedDates.CreatedAt,
        }));
    }
}

internal sealed class MunicipalityConfiguration : IEntityTypeConfiguration<Municipality>
{
    public void Configure(EntityTypeBuilder<Municipality> builder)
    {
        builder.Property(municipality => municipality.Name).HasColumnName("Municipality_Name").HasMaxLength(Municipality.NameMaxLength);
        builder.HasOne<Province>().WithMany().HasForeignKey(municipality => municipality.ProvinceId);
        builder.HasActiveUniqueIndex(municipality => municipality.ProvinceId, municipality => municipality.Name).HasDatabaseName("UK_Municipalities_ID_Province_Municipality_Name");
        builder.HasData(CubaDivision.Rows.Select(row => new
        {
            Id = row.MunicipalityId,
            row.ProvinceId,
            Name = row.Municipality,
            IsActive = false,
            Deleted = false,
            SeedDates.CreatedAt,
        }));
    }
}
