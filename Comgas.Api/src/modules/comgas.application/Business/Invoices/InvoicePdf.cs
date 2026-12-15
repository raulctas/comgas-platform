using Comgas.Application.Business.Orders;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain;
using Comgas.Domain.Invoices;
using Comgas.Domain.Orders;

namespace Comgas.Application.Business.Invoices;

/// <summary>Representación impresa de la factura (o nota de crédito) a partir de la Invoice guardada.</summary>
public interface IInvoiceReportGenerator
{
    byte[] Generate(Invoice invoice, string languageCode);
}

public sealed record InvoiceFileDto(string FileName, byte[] Content)
{
    public const string ContentType = "application/pdf";
}

public static class InvoicePdf
{
    /// <summary>Tipo de adjunto de order.invoice_issued: el PDF de la factura de TemplateData.invoiceId.</summary>
    public const string AttachmentKind = "invoice-pdf";

    public static InvoiceFileDto File(Invoice invoice, byte[] content) => new($"{invoice.InvoiceNumberValue}.pdf", content);
}

/// <summary>GET ~/orders/{código}/invoice: PDF de la factura del pedido; 404 hasta que la DGII la acepta.</summary>
public sealed record GetOrderInvoiceQuery(string ReservationCode, string? AccessToken) : Query<InvoiceFileDto>;

public sealed class GetOrderInvoiceQueryHandler(IOrderRepository orders, IUserContextProvider users, IInvoiceRepository invoices, IInvoiceReportGenerator reports)
    : QueryHandler<GetOrderInvoiceQuery, InvoiceFileDto>
{
    public override async Task<InvoiceFileDto> Handle(GetOrderInvoiceQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var order = await OrderAccess.Find(orders, users, query.ReservationCode, query.AccessToken, cancellationToken);
        var invoice = await invoices.FindInvoiceOfOrder(order.Id, cancellationToken);
        if (invoice is null || !invoice.IsAccepted)
        {
            throw new NotFoundException(nameof(Invoice), query.ReservationCode, ComgasErrors.InvoiceNotAvailable);
        }

        return InvoicePdf.File(invoice, reports.Generate(invoice, order.LanguageCode));
    }
}

/// <summary>GET ~/management/invoices/{número}: PDF de cualquier factura o nota de crédito (gestión).</summary>
public sealed record GetInvoicePdfQuery(string InvoiceNumber) : Query<InvoiceFileDto>;

public sealed class GetInvoicePdfQueryHandler(IInvoiceRepository invoices, IInvoiceReportGenerator reports) : QueryHandler<GetInvoicePdfQuery, InvoiceFileDto>
{
    public override async Task<InvoiceFileDto> Handle(GetInvoicePdfQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var invoice = await invoices.FindByNumber(query.InvoiceNumber, cancellationToken)
            ?? throw new NotFoundException(nameof(Invoice), query.InvoiceNumber, ComgasErrors.InvoiceNotAvailable);
        return InvoicePdf.File(invoice, reports.Generate(invoice, "es"));
    }
}
