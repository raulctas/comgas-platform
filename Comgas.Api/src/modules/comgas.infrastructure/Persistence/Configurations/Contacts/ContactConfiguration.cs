using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.Domain.Contacts;
using Comgas.Domain.Contracts;
using Comgas.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Comgas.Infrastructure.Persistence.Configurations.Contacts;

internal sealed class ContactConfiguration : IEntityTypeConfiguration<Contact>
{
    public void Configure(EntityTypeBuilder<Contact> builder)
    {
        builder.Property(contact => contact.OwnerUserId).HasColumnName("ID_User_Owner");
        builder.HasOne<User>().WithMany().HasForeignKey(contact => contact.OwnerUserId);
        builder.Property(contact => contact.FullName).HasMaxLength(Contact.FullNameMaxLength);
        builder.Property(contact => contact.NationalId)
            .HasConversion(nationalId => nationalId.Value, value => new NationalId(value))
            .HasMaxLength(11)
            .IsFixedLength();
        builder.Property(contact => contact.Phone).HasConversion(phone => phone.Value, value => new PhoneNumber(value)).HasMaxLength(16);
        builder.HasActiveUniqueIndex(contact => contact.OwnerUserId, contact => contact.NationalId);
    }
}
