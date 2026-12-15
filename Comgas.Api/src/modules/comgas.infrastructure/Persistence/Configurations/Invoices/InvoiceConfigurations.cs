using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Infrastructure.Persistence.Enumerations;
using Comgas.Domain.Invoices;
using Comgas.Domain.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Comgas.Infrastructure.Persistence.Configurations.Invoices;

internal sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.HasEnumeration(invoice => invoice.Kind);
        builder.HasEnumeration(invoice => invoice.ElectronicStatus);
        builder.HasOne<Invoice>().WithMany().HasForeignKey(invoice => invoice.ReferencedInvoiceId);
        builder.HasOne<Order>().WithMany().HasForeignKey(invoice => invoice.OrderId);
        builder.Ignore(invoice => invoice.Number);
        builder.Property(invoice => invoice.InvoiceNumberValue).HasColumnName("Invoice_Number").HasMaxLength(20);
        builder.Property(invoice => invoice.InvoiceSeries).HasMaxLength(4);
        builder.Property(invoice => invoice.IssuerLegalName).HasMaxLength(200);
        builder.Property(invoice => invoice.IssuerTaxId).HasColumnName("Issuer_Tax_ID").HasMaxLength(11);
        builder.Property(invoice => invoice.ServiceProviderName).HasMaxLength(200);
        builder.Property(invoice => invoice.IssuerAddress).HasMaxLength(300);
        builder.Property(invoice => invoice.CustomerName).HasMaxLength(200);
        builder.Property(invoice => invoice.CustomerEmail).HasMaxLength(254);
        builder.Property(invoice => invoice.ContractNumber).HasMaxLength(20);
        builder.Property(invoice => invoice.CustomerTaxId).HasColumnName("Customer_Tax_ID").HasMaxLength(11);
        builder.ComplexProperty(invoice => invoice.Subtotal, money =>
        {
            money.Property(value => value.Amount).HasColumnName("Subtotal_Amount").IsAmount();
            money.Property(value => value.CurrencyId).HasColumnName("ID_Currency_Subtotal").IsCurrency();
        });
        builder.ComplexProperty(invoice => invoice.Tax, money =>
        {
            money.Property(value => value.Amount).HasColumnName("Tax_Amount").IsAmount();
            money.Property(value => value.CurrencyId).HasColumnName("ID_Currency_Tax").IsCurrency();
        });
        builder.ComplexProperty(invoice => invoice.Total, money =>
        {
            money.Property(value => value.Amount).HasColumnName("Total_Amount").IsAmount();
            money.Property(value => value.CurrencyId).HasColumnName("ID_Currency").IsCurrency();
        });
        builder.Property(invoice => invoice.ElectronicType).HasMaxLength(2).IsFixedLength();
        builder.Property(invoice => invoice.ElectronicNcf).HasColumnName("Electronic_NCF").HasMaxLength(13);
        builder.Property(invoice => invoice.SecurityCode).HasMaxLength(6);
        builder.Property(invoice => invoice.ProviderTrackId).HasColumnName("Provider_Track_ID").HasMaxLength(100);
        builder.Property(invoice => invoice.ElectronicLastError).HasMaxLength(500);
        builder.Property(invoice => invoice.CorrelationId).HasMaxLength(32).IsFixedLength();
        builder.HasIndex(invoice => invoice.InvoiceNumberValue).IsUnique().HasDatabaseName("UK_Invoices_Invoice_Number");
        builder.HasIndex(invoice => new { invoice.InvoiceSeries, invoice.InvoiceYear, invoice.InvoiceSequence }).IsUnique().HasDatabaseName("UK_Invoices_Series_Year_Sequence");
        builder.HasIndex(invoice => invoice.ElectronicNcf).HasDatabaseName("IDX_Invoices_Electronic_NCF");
        builder.HasIndex(invoice => new { invoice.ElectronicStatus, invoice.ElectronicNextAttemptAt }).HasDatabaseName("IDX_Invoices_Electronic_Pending");
        builder.HasIndex(invoice => invoice.CorrelationId).HasDatabaseName("IDX_Invoices_Correlation_ID");
        builder.HasMany(invoice => invoice.Lines).WithOne().HasForeignKey(line => line.InvoiceId);
        builder.Navigation(invoice => invoice.Lines).AutoInclude();
    }
}

internal sealed class InvoiceLineConfiguration : IEntityTypeConfiguration<InvoiceLine>
{
    public void Configure(EntityTypeBuilder<InvoiceLine> builder)
    {
        builder.Property(line => line.Description).HasMaxLength(200);
        builder.Property(line => line.UnitPriceAmount).IsAmount();
        builder.Property(line => line.LineTotalAmount).IsAmount();
    }
}

internal sealed class InvoiceIssuerConfiguration : IEntityTypeConfiguration<InvoiceIssuer>
{
    public void Configure(EntityTypeBuilder<InvoiceIssuer> builder)
    {
        builder.Property(issuer => issuer.LegalName).HasMaxLength(200);
        builder.Property(issuer => issuer.TaxId).HasColumnName("Tax_ID").HasMaxLength(11);
        builder.Property(issuer => issuer.ElectronicType).HasMaxLength(2).IsFixedLength();
        builder.Property(issuer => issuer.ServiceProviderName).HasMaxLength(200);
        builder.Property(issuer => issuer.Address).HasMaxLength(300);
        builder.Property(issuer => issuer.CountryId).HasColumnName("ID_Country").HasMaxLength(2).IsFixedLength();
        builder.Property(issuer => issuer.Email).HasMaxLength(254);
        builder.Property(issuer => issuer.Phone).HasMaxLength(20);
        builder.Property(issuer => issuer.InvoiceSeries).HasMaxLength(4);
        builder.Property(issuer => issuer.CreditNoteSeries).HasMaxLength(4);
        builder.Property(issuer => issuer.LegalText).HasMaxLength(1000);
    }
}

/// <summary>Último correlativo de cada serie y año (InvoiceNumberSequences).</summary>
internal sealed class InvoiceNumberSequenceRow
{
    public string InvoiceSeries { get; set; } = string.Empty;

    public int SequenceYear { get; set; }

    public int LastValue { get; set; }
}

internal sealed class InvoiceNumberSequenceConfiguration : IEntityTypeConfiguration<InvoiceNumberSequenceRow>
{
    public void Configure(EntityTypeBuilder<InvoiceNumberSequenceRow> builder)
    {
        builder.ToTable("InvoiceNumberSequences");
        builder.HasKey(row => new { row.InvoiceSeries, row.SequenceYear });
        builder.Property(row => row.InvoiceSeries).HasMaxLength(4);
    }
}
