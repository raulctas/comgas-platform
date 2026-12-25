using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Infrastructure.Persistence.Enumerations;
using Comgas.Domain.Contacts;
using Comgas.Domain.Contracts;
using Comgas.Domain.Locations;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Comgas.Infrastructure.Persistence.Configurations.Contracts;

internal sealed class ContractConfiguration : IEntityTypeConfiguration<Contract>
{
    public void Configure(EntityTypeBuilder<Contract> builder)
    {
        builder.Property(contract => contract.Number)
            .HasColumnName("Contract_Number")
            .HasConversion(number => number.Value, value => ContractNumber.Parse(value))
            .HasMaxLength(ContractNumber.Length)
            .IsFixedLength();
        builder.HasEnumeration(contract => contract.Segment);
        builder.HasEnumeration(contract => contract.BusinessType);
        builder.Property(contract => contract.BusinessName).HasMaxLength(Contract.BusinessNameMaxLength);
        builder.Property(contract => contract.TaxId).HasMaxLength(Contract.TaxIdMaxLength);
        builder.Property(contract => contract.HolderFullName).HasMaxLength(Contract.HolderFullNameMaxLength);
        builder.Property(contract => contract.NationalId)
            .HasConversion(nationalId => nationalId!.Value, value => new NationalId(value))
            .HasMaxLength(11)
            .IsFixedLength();
        builder.Property(contract => contract.Phone).HasConversion(phone => phone!.Value, value => new PhoneNumber(value)).HasMaxLength(16);
        builder.Property(contract => contract.Email).HasMaxLength(Contract.EmailMaxLength);
        builder.Property(contract => contract.Address).HasMaxLength(Contract.AddressMaxLength);
        builder.HasOne<Municipality>().WithMany().HasForeignKey(contract => contract.MunicipalityId);
        builder.Property(contract => contract.PreferredPickupPointId).HasColumnName("ID_Pickup_Point_Preferred");
        builder.HasOne<PickupPoint>().WithMany().HasForeignKey(contract => contract.PreferredPickupPointId);
        builder.Property(contract => contract.PreferredContactId).HasColumnName("ID_Contact_Preferred");
        builder.HasOne<Contact>().WithMany().HasForeignKey(contract => contract.PreferredContactId);
        builder.HasEnumeration(contract => contract.Status);
        builder.Property(contract => contract.OwnerUserId).HasColumnName("ID_User_Owner");
        builder.HasOne<User>().WithMany().HasForeignKey(contract => contract.OwnerUserId);
        builder.Property(contract => contract.LanguageCode).HasMaxLength(2).IsFixedLength();
        builder.Property(contract => contract.TermsVersion).HasMaxLength(Contract.TermsVersionMaxLength);
        builder.Property(contract => contract.TermsLanguageCode).HasMaxLength(2).IsFixedLength();
        builder.Ignore(contract => contract.CanBuy);
        builder.HasMany(contract => contract.Changes).WithOne().HasForeignKey(change => change.ContractId);
        builder.Navigation(contract => contract.Changes).HasField("_changes").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasActiveUniqueIndex(contract => contract.Number);
        builder.HasActiveUniqueIndex(contract => contract.OwnerUserId);
        builder.HasIndex(contract => contract.IdempotencyKey).IsUnique().HasDatabaseName("UK_Contracts_Idempotency_Key");
        builder.HasIndex(contract => contract.NationalId);
        builder.HasIndex(contract => new { contract.MunicipalityId, contract.Status });
    }
}

internal sealed class ContractChangeConfiguration : IEntityTypeConfiguration<ContractChange>
{
    public void Configure(EntityTypeBuilder<ContractChange> builder)
    {
        builder.Property(change => change.Id).ValueGeneratedNever();
        builder.HasEnumeration(change => change.StatusTo);
        builder.Property(change => change.ChangedFields).HasMaxLength(ContractChange.ChangedFieldsMaxLength);
        builder.Property(change => change.Note).HasMaxLength(ContractChange.NoteMaxLength);
    }
}

/// <summary>Último correlativo de contrato de cada año (ContractNumberSequences).</summary>
internal sealed class ContractNumberSequenceRow
{
    public int SequenceYear { get; set; }

    public int LastValue { get; set; }
}

internal sealed class ContractNumberSequenceConfiguration : IEntityTypeConfiguration<ContractNumberSequenceRow>
{
    public void Configure(EntityTypeBuilder<ContractNumberSequenceRow> builder)
    {
        builder.ToTable("ContractNumberSequences");
        builder.HasKey(row => row.SequenceYear);
        builder.Property(row => row.SequenceYear).ValueGeneratedNever();
    }
}
