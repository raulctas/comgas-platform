using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Infrastructure.Persistence.Enumerations;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Comgas.Infrastructure.Persistence.Configurations.Orders;

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.HasOne<Order>().WithMany().HasForeignKey(payment => payment.OrderId);
        builder.HasEnumeration(payment => payment.Kind);
        builder.HasEnumeration(payment => payment.Provider);
        builder.HasEnumeration(payment => payment.Status);
        builder.Property(payment => payment.ProviderReference).HasMaxLength(Payment.ProviderReferenceMaxLength);
        builder.ComplexProperty(payment => payment.Amount, money =>
        {
            money.Property(value => value.Amount).HasColumnName("Amount").IsAmount();
            money.Property(value => value.CurrencyId).HasColumnName("ID_Currency").IsCurrency();
        });
        builder.HasOne<Payment>().WithMany().HasForeignKey(payment => payment.RefundedPaymentId);
        builder.Property(payment => payment.RefundedAmount).IsAmount();
        builder.Ignore(payment => payment.RefundableAmount);
        builder.Property(payment => payment.ProviderNotification).HasColumnType("json");
        builder.HasIndex(payment => new { payment.Provider, payment.ProviderReference }).IsUnique().HasDatabaseName("UK_Payments_ID_Payment_Provider_Provider_Reference");
        builder.HasIndex(payment => new { payment.OrderId, payment.Status });
    }
}
