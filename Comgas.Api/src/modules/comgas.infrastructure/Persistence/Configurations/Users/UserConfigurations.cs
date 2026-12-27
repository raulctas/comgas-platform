using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Infrastructure.Persistence.Enumerations;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Comgas.Infrastructure.Persistence.Configurations.Users;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasEnumeration(user => user.Role);
        builder.Property(user => user.Email).HasMaxLength(User.EmailMaxLength);
        builder.Property(user => user.FullName).HasMaxLength(User.FullNameMaxLength);
        builder.Property(user => user.PasswordHash).HasMaxLength(200);
        builder.Property(user => user.TwoFactorSecretProtected).HasColumnName("Two_Factor_Secret").HasMaxLength(500);
        builder.Property(user => user.LanguageCode).HasMaxLength(2).IsFixedLength();
        builder.Property(user => user.PasswordTokenHash).HasMaxLength(64).IsFixedLength();
        builder.Property(user => user.EmailTokenHash).HasMaxLength(64).IsFixedLength();
        builder.Property(user => user.Phone).HasMaxLength(User.PhoneMaxLength);
        builder.Property(user => user.CountryId).HasMaxLength(2).IsFixedLength();
        builder.Property(user => user.TermsVersion).HasMaxLength(20);
        builder.HasMany<ManagerPickupPoint>("_pickupPoints").WithOne().HasForeignKey(point => point.UserId);
        builder.Ignore(user => user.PickupPointIds);
        builder.Ignore(user => user.IsStaff);
        builder.HasActiveUniqueIndex(user => user.Email);
    }
}

internal sealed class ManagerPickupPointConfiguration : IEntityTypeConfiguration<ManagerPickupPoint>
{
    public void Configure(EntityTypeBuilder<ManagerPickupPoint> builder)
    {
        builder.Property(point => point.Id).ValueGeneratedNever();
        builder.HasOne<PickupPoint>().WithMany().HasForeignKey(point => point.PickupPointId);
        builder.HasActiveUniqueIndex(point => point.UserId, point => point.PickupPointId).HasDatabaseName("UK_ManagerPickupPoints_ID_User_ID_Pickup_Point");
    }
}

internal sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.HasOne<User>().WithMany().HasForeignKey(session => session.UserId);
        builder.Property(session => session.SessionKeyHash).HasMaxLength(64).IsFixedLength();
        builder.Property(session => session.TicketData).HasColumnType("varbinary(8000)");
        builder.HasIndex(session => session.SessionKeyHash).IsUnique().HasDatabaseName("UK_UserSessions_Session_Key_Hash");
    }
}
