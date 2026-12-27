using Comgas.BuildingBlocks.Infrastructure.Persistence.Enumerations;
using Comgas.Domain.Complaints;
using Comgas.Domain.Orders;
using Comgas.Domain.PickupPoints;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Comgas.Infrastructure.Persistence.Configurations.Complaints;

internal sealed class ComplaintConfiguration : IEntityTypeConfiguration<Complaint>
{
    public void Configure(EntityTypeBuilder<Complaint> builder)
    {
        builder.Property(complaint => complaint.TrackingCode).HasMaxLength(Complaint.TrackingCodeLength).IsFixedLength();
        builder.HasIndex(complaint => complaint.TrackingCode).IsUnique().HasDatabaseName("UK_Complaints_Tracking_Code");
        builder.HasEnumeration(complaint => complaint.Type);
        builder.HasEnumeration(complaint => complaint.Status);
        builder.HasOne<PickupPoint>().WithMany().HasForeignKey(complaint => complaint.PickupPointId);

        // Sin clave foránea: es lo que escribió quien la envía.
        builder.Property(complaint => complaint.ReservationCode)
            .HasConversion(code => code!.Value, value => ReservationCode.Parse(value))
            .HasMaxLength(ReservationCode.Length)
            .IsFixedLength();
        builder.Property(complaint => complaint.Message).HasMaxLength(Complaint.MessageMaxLength);
        builder.Property(complaint => complaint.SenderName).HasMaxLength(Complaint.SenderNameMaxLength);
        builder.Property(complaint => complaint.SenderEmail).HasMaxLength(Complaint.SenderEmailMaxLength);
        builder.Property(complaint => complaint.LanguageCode).HasMaxLength(2).IsFixedLength();
        builder.HasIndex(complaint => complaint.CreatedAt);
    }
}
