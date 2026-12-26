using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Infrastructure.Persistence.Enumerations;
using Comgas.Domain.Contacts;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;
using Comgas.Domain.Locations;
using Comgas.Domain.Orders;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Comgas.Infrastructure.Persistence.Configurations.Orders;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.Property(order => order.ReservationCode)
            .HasConversion(code => code.Value, value => ReservationCode.Parse(value))
            .HasMaxLength(ReservationCode.Length)
            .IsFixedLength();
        builder.HasOne<Contract>().WithMany().HasForeignKey(order => order.ContractId);
        builder.HasOne<PickupPoint>().WithMany().HasForeignKey(order => order.PickupPointId);
        builder.ComplexProperty(order => order.Holder, holder =>
        {
            holder.Property(value => value.FullName).HasColumnName("Holder_Full_Name").HasMaxLength(Contract.HolderFullNameMaxLength);
            holder.Property(value => value.NationalId).HasColumnName("Holder_National_ID").HasMaxLength(11).IsFixedLength();
            holder.Property(value => value.Phone).HasColumnName("Holder_Phone").HasMaxLength(16);
            holder.Property(value => value.Email).HasColumnName("Holder_Email").HasMaxLength(Contract.EmailMaxLength);
            holder.Property(value => value.MunicipalityId).HasColumnName("ID_Municipality_Holder");
        });
        builder.ComplexProperty(order => order.Payer, payer =>
        {
            payer.Property(value => value.FullName).HasColumnName("Payer_Full_Name").HasMaxLength(PayerDetails.FullNameMaxLength);
            payer.Property(value => value.Email).HasColumnName("Payer_Email").HasMaxLength(PayerDetails.EmailMaxLength);
            payer.Property(value => value.Phone).HasColumnName("Payer_Phone").HasMaxLength(30);
            payer.Property(value => value.CountryId).HasColumnName("ID_Country_Payer").HasMaxLength(2).IsFixedLength();
            payer.Ignore(value => value.EmailMasked);
        });
        builder.Property(order => order.CustomerUserId).HasColumnName("ID_User_Customer");
        builder.ComplexProperty(order => order.Pickup, pickup =>
        {
            pickup.Property(value => value.ContactId).HasColumnName("ID_Contact_Pickup");
            pickup.Property(value => value.FullName).HasColumnName("Pickup_Full_Name").HasMaxLength(Contact.FullNameMaxLength);
            pickup.Property(value => value.NationalId).HasColumnName("Pickup_National_ID").HasMaxLength(11).IsFixedLength();
            pickup.Property(value => value.Phone).HasColumnName("Pickup_Phone").HasMaxLength(16);
        });
        builder.Property(order => order.MessengerContactId).HasColumnName("ID_Contact_Messenger");
        builder.Property(order => order.MessengerFullName).HasColumnName("Messenger_Full_Name").HasMaxLength(Contact.FullNameMaxLength);
        builder.Property(order => order.MessengerNationalId).HasColumnName("Messenger_National_ID").HasMaxLength(11).IsFixedLength();
        builder.Property(order => order.MessengerPhone).HasColumnName("Messenger_Phone").HasMaxLength(16);
        builder.Ignore(order => order.Messenger);
        builder.Property(order => order.CollectorFullName).HasColumnName("Collector_Full_Name").HasMaxLength(Contact.FullNameMaxLength);
        builder.Property(order => order.CollectorNationalId).HasColumnName("Collector_National_ID").HasMaxLength(11).IsFixedLength();
        builder.Ignore(order => order.ExpectedCollector);
        builder.Ignore(order => order.CollectedByName);
        builder.Property(order => order.AccessTokenHash).HasMaxLength(64).IsFixedLength();
        builder.Property(order => order.ProtectedPickupCode).HasMaxLength(500);
        builder.Ignore(order => order.HasPickupCode);
        builder.HasEnumeration(order => order.Status);
        builder.ComplexProperty(order => order.Subtotal, money =>
        {
            money.Property(value => value.Amount).HasColumnName("Subtotal_Amount").IsAmount();
            money.Property(value => value.CurrencyId).HasColumnName("ID_Currency_Subtotal").IsCurrency();
        });
        builder.ComplexProperty(order => order.Total, money =>
        {
            money.Property(value => value.Amount).HasColumnName("Total_Amount").IsAmount();
            money.Property(value => value.CurrencyId).HasColumnName("ID_Currency").IsCurrency();
        });
        builder.Property(order => order.LanguageCode).HasMaxLength(2).IsFixedLength();
        builder.Property(order => order.TermsVersion).HasMaxLength(Contract.TermsVersionMaxLength);
        builder.HasMany(order => order.Lines).WithOne().HasForeignKey(line => line.OrderId);
        builder.Navigation(order => order.Lines).HasField("_lines").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(order => order.Events).WithOne().HasForeignKey(item => item.OrderId);
        builder.Navigation(order => order.Events).HasField("_events").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(order => order.DeliveryCylinders).WithOne().HasForeignKey(item => item.OrderId);
        builder.Navigation(order => order.DeliveryCylinders).HasField("_deliveryCylinders").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Ignore(order => order.CylindersToDeliverQuantity);
        builder.HasIndex(order => order.ReservationCode).IsUnique().HasDatabaseName("UK_Orders_Reservation_Code");
        builder.HasIndex(order => order.IdempotencyKey).IsUnique().HasDatabaseName("UK_Orders_Idempotency_Key");
        builder.HasIndex(order => new { order.Status, order.PickupAvailableFrom });
        builder.HasIndex(order => new { order.PickupPointId, order.Status });
        builder.HasIndex(order => order.NotCollectedAt);
        builder.HasIndex(order => new { order.ContractId, order.CreatedAt });
        builder.HasIndex(order => new { order.CustomerUserId, order.CreatedAt });
    }
}

internal sealed class OrderLineConfiguration : IEntityTypeConfiguration<OrderLine>
{
    public void Configure(EntityTypeBuilder<OrderLine> builder)
    {
        builder.Property(line => line.Id).ValueGeneratedNever();
        builder.HasOne<Product>().WithMany().HasForeignKey(line => line.ProductId);
        builder.Property(line => line.ProductName).HasMaxLength(Product.NameMaxLength);
        builder.Property(line => line.ProductNameEnglish).HasMaxLength(Product.NameMaxLength);
        builder.Property(line => line.ProductSlug).HasMaxLength(Product.SlugMaxLength);
        builder.HasEnumeration(line => line.ProductType);
        builder.Property(line => line.UnitPriceAmount).IsAmount();
        builder.Property(line => line.LineTotalAmount).IsAmount();
    }
}

internal sealed class OrderEventConfiguration : IEntityTypeConfiguration<OrderEvent>
{
    public void Configure(EntityTypeBuilder<OrderEvent> builder)
    {
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.HasEnumeration(item => item.Type).HasColumnName("ID_Order_Event_Type");
        builder.HasEnumeration(item => item.StatusFrom).HasColumnName("ID_Order_Status_From");
        builder.HasEnumeration(item => item.StatusTo).HasColumnName("ID_Order_Status_To");
        builder.Property(item => item.Note).HasMaxLength(OrderEvent.NoteMaxLength);
        builder.Property(item => item.EventData).HasColumnType("json");
        builder.HasIndex(item => new { item.OrderId, item.CreatedAt });
    }
}

internal sealed class OrderDeliveryCylinderConfiguration : IEntityTypeConfiguration<OrderDeliveryCylinder>
{
    public void Configure(EntityTypeBuilder<OrderDeliveryCylinder> builder)
    {
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.HasOne<Cylinder>().WithMany().HasForeignKey(item => item.CylinderId);
        builder.Property(item => item.SerialNumber).HasMaxLength(Cylinder.SerialNumberMaxLength);
        builder.HasEnumeration(item => item.Direction);
        builder.Property(item => item.GrossWeightKilograms).IsWeight();
        builder.Property(item => item.NetWeightKilograms).IsWeight();
    }
}

internal sealed class CylinderConfiguration : IEntityTypeConfiguration<Cylinder>
{
    public void Configure(EntityTypeBuilder<Cylinder> builder)
    {
        builder.Property(cylinder => cylinder.SerialNumber).HasMaxLength(Cylinder.SerialNumberMaxLength);
        builder.Property(cylinder => cylinder.WeightKilograms).IsWeight();
        builder.Property(cylinder => cylinder.TareWeightKilograms).IsWeight();
        builder.HasOne<Contract>().WithMany().HasForeignKey(cylinder => cylinder.ContractId);
        builder.Property(cylinder => cylinder.LastOrderId).HasColumnName("ID_Order_Last");
        builder.HasOne<Order>().WithMany().HasForeignKey(cylinder => cylinder.LastOrderId);
        builder.HasActiveUniqueIndex(cylinder => cylinder.SerialNumber);
        builder.HasIndex(cylinder => cylinder.ContractId);
    }
}
