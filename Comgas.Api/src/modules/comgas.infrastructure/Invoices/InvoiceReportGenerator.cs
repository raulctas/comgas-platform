using System.Globalization;
using System.Text.Json;
using Comgas.Application.Business.Emails;
using Comgas.Application.Business.Invoices;
using Comgas.Domain.Emails;
using Comgas.Domain.Invoices;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Comgas.Infrastructure.Invoices;

/// <summary>Factura o nota de crédito en PDF (QuestPDF, licencia Community) con los datos guardados al emitirla.</summary>
public sealed class InvoiceReportGenerator : IInvoiceReportGenerator
{
    static InvoiceReportGenerator() => QuestPDF.Settings.License = LicenseType.Community;

    public byte[] Generate(Invoice invoice, string languageCode)
    {
        ArgumentNullException.ThrowIfNull(invoice);
        var english = languageCode == EmailLanguage.English;
        var culture = CultureInfo.GetCultureInfo(english ? "en-US" : "es-DO");
        string T(string es, string en) => english ? en : es;
        string M(decimal amount) => string.Create(CultureInfo.InvariantCulture, $"{amount:0.00} {invoice.Total.CurrencyId}");
        var title = invoice.Kind == InvoiceKind.CreditNote ? T("Nota de crédito", "Credit note") : T("Factura", "Invoice");

        return Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(40);
            page.DefaultTextStyle(text => text.FontSize(10));
            page.Header().Row(row =>
            {
                row.RelativeItem().Column(column =>
                {
                    column.Item().Text(invoice.IssuerLegalName).Bold().FontSize(14);
                    column.Item().Text($"RNC {invoice.IssuerTaxId}");
                    column.Item().Text(invoice.IssuerAddress);
                    column.Item().Text(T($"Entrega en Cuba: {invoice.ServiceProviderName}", $"Delivery in Cuba: {invoice.ServiceProviderName}"));
                });
                row.RelativeItem().AlignRight().Column(column =>
                {
                    column.Item().Text($"{title} {invoice.InvoiceNumberValue}").Bold().FontSize(14);
                    column.Item().Text($"e-NCF {invoice.ElectronicNcf}");
                    column.Item().Text(invoice.IssuedAt.ToString("d", culture));
                    if (invoice.SecurityCode is not null)
                    {
                        column.Item().Text(T($"Código de seguridad {invoice.SecurityCode}", $"Security code {invoice.SecurityCode}"));
                    }
                });
            });
            page.Content().PaddingVertical(20).Column(column =>
            {
                column.Item().Text(T("Cliente", "Customer")).Bold();
                column.Item().Text(invoice.CustomerName);
                column.Item().Text(invoice.CustomerEmail);
                column.Item().Text(T($"Contrato {invoice.ContractNumber}", $"Contract {invoice.ContractNumber}"));
                column.Item().PaddingTop(15).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(4);
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                    });
                    table.Header(header =>
                    {
                        header.Cell().Text(T("Concepto", "Description")).Bold();
                        header.Cell().AlignRight().Text(T("Cantidad", "Qty")).Bold();
                        header.Cell().AlignRight().Text(T("Precio", "Price")).Bold();
                        header.Cell().AlignRight().Text(T("Importe", "Amount")).Bold();
                    });
                    foreach (var line in invoice.Lines)
                    {
                        table.Cell().Text(line.Description);
                        table.Cell().AlignRight().Text(line.ItemsQuantity.ToString(culture));
                        table.Cell().AlignRight().Text(M(line.UnitPriceAmount));
                        table.Cell().AlignRight().Text(M(line.LineTotalAmount));
                    }
                });
                column.Item().PaddingTop(10).AlignRight().Text($"Subtotal {M(invoice.Subtotal.Amount)}");
                column.Item().AlignRight().Text($"{T("Impuestos", "Taxes")} {M(invoice.Tax.Amount)}");
                column.Item().AlignRight().Text($"Total {M(invoice.Total.Amount)}").Bold();
            });
            page.Footer().AlignCenter().Text(T(
                "Representación impresa de un comprobante fiscal electrónico. Servicio prestado desde Zona Franca.",
                "Printed representation of an electronic tax receipt. Service provided from a Free Trade Zone.")).FontSize(8);
        })).GeneratePdf();
    }
}

/// <summary>Adjunta a order.invoice_issued el PDF de la factura de TemplateData.invoiceId.</summary>
public sealed class InvoicePdfAttachmentProvider(IInvoiceRepository invoices, IInvoiceReportGenerator reports) : IEmailAttachmentProvider
{
    public string Kind => InvoicePdf.AttachmentKind;

    public async Task<IReadOnlyList<EmailAttachment>> GetAttachments(OutboxEmail email, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(email);
        using var data = JsonDocument.Parse(email.TemplateData);
        var invoice = await invoices.GetById(Guid.Parse(data.RootElement.GetProperty("invoiceId").GetString()!), cancellationToken);
        var file = InvoicePdf.File(invoice, reports.Generate(invoice, email.LanguageCode));
        return [new EmailAttachment(file.FileName, InvoiceFileDto.ContentType, file.Content, null)];
    }
}
