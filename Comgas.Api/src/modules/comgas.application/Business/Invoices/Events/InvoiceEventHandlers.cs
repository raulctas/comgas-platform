using System.Globalization;
using System.Text.Json;
using Comgas.Application.Business.Contracts;
using Comgas.Application.Business.Payments;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain;
using Comgas.Domain.Contracts;
using Comgas.Domain.Emails;
using Comgas.Domain.Invoices;
using Comgas.Domain.Orders;
using Microsoft.Extensions.Options;

namespace Comgas.Application.Business.Invoices.Events;

/// <summary>
/// Emite la factura del pedido al confirmarse el pago, en la misma transacción: si algo falla no queda ni el pago ni el
/// número consumido (numeración sin huecos). Idempotente: un pedido tiene una sola factura.
/// </summary>
public sealed class IssueInvoiceWhenPaidOrderDomainEventHandler(
    IOrderRepository orders,
    IContractRepository contracts,
    IInvoiceRepository invoices,
    IInvoiceIssuerRepository issuers,
    IInvoiceNumberSequence sequence,
    IDateTimeProvider clock,
    IOptions<InvoiceOptions> options) : DomainEventHandler<PaidOrderDomainEvent>
{
    public override async Task Handle(PaidOrderDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        if (await invoices.FindInvoiceOfOrder(domainEvent.OrderId, cancellationToken) is not null)
        {
            return;
        }

        var issuer = await issuers.FindCurrent(cancellationToken);
        if (issuer is null || (issuer.IsProvisional && !options.Value.AllowProvisionalIssuer))
        {
            throw new ComgasException(ComgasErrors.InvoiceIssuerNotConfigured, "The invoice issuer is not configured.");
        }

        var order = await orders.GetById(domainEvent.OrderId, cancellationToken);
        var contract = await contracts.GetById(order.ContractId, cancellationToken);
        var year = clock.UtcNow.Year;
        var number = new InvoiceNumber(issuer.InvoiceSeries, year, await sequence.Next(issuer.InvoiceSeries, year, cancellationToken));
        invoices.Insert(Invoice.IssueFor(order, contract.Number.Value, number, issuer, clock.UtcNow));
    }
}

/// <summary>Aceptada por la DGII: order.invoice_issued al pagador con el e-NCF.</summary>
public sealed class QueueInvoiceIssuedEmailWhenAcceptedInvoiceDomainEventHandler(IInvoiceRepository invoices, IOrderRepository orders, IOutboxEmailRepository outboxEmails, IOrderLinks links)
    : DomainEventHandler<AcceptedInvoiceDomainEvent>
{
    public override async Task Handle(AcceptedInvoiceDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        var invoice = await invoices.GetById(domainEvent.InvoiceId, cancellationToken);
        var order = await orders.GetById(invoice.OrderId, cancellationToken);
        var data = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["invoiceId"] = invoice.Id.ToString(),
            ["payerName"] = invoice.CustomerName,
            ["reservationCode"] = order.ReservationCode.Value,
            ["invoiceNumber"] = invoice.InvoiceNumberValue,
            ["electronicNcf"] = invoice.ElectronicNcf ?? string.Empty,
            ["amount"] = invoice.Total.Amount.ToString("0.00", CultureInfo.InvariantCulture),
            ["isCreditNote"] = invoice.Kind == InvoiceKind.CreditNote ? "1" : string.Empty,
            ["orderUrl"] = links.TrackingUrl(order),
        });
        outboxEmails.Insert(OutboxEmail.Queue(invoice.CustomerEmail, EmailTemplateCode.OrderInvoiceIssued, order.LanguageCode, data, attachmentKind: InvoicePdf.AttachmentKind));
    }
}

/// <summary>Reembolso: nota de crédito en Pending por el importe, que el mismo worker envía a la DGII.</summary>
public sealed class IssueCreditNoteWhenRefundedOrderDomainEventHandler(
    IInvoiceRepository invoices,
    IInvoiceIssuerRepository issuers,
    IInvoiceNumberSequence sequence,
    IDateTimeProvider clock) : DomainEventHandler<RefundedOrderDomainEvent>
{
    public override async Task Handle(RefundedOrderDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        var invoice = await invoices.FindInvoiceOfOrder(domainEvent.OrderId, cancellationToken)
            ?? throw new InvalidOperationException($"Order {domainEvent.OrderId} has no invoice.");
        var issuer = await issuers.FindCurrent(cancellationToken)
            ?? throw new ComgasException(ComgasErrors.InvoiceIssuerNotConfigured, "The invoice issuer is not configured.");
        var credited = await invoices.GetCreditedAmount(invoice.Id, cancellationToken);
        var year = clock.UtcNow.Year;
        var number = new InvoiceNumber(issuer.CreditNoteSeries, year, await sequence.Next(issuer.CreditNoteSeries, year, cancellationToken));
        invoices.Insert(Invoice.IssueCreditNoteFor(invoice, domainEvent.Amount, credited, number, issuer, clock.UtcNow));
    }
}

/// <summary>Rechazada por la DGII: staff.invoice_rejected a administración, con el motivo.</summary>
public sealed class QueueStaffEmailWhenRejectedInvoiceDomainEventHandler(IInvoiceRepository invoices, IOutboxEmailRepository outboxEmails, IOptions<InvoiceOptions> options)
    : DomainEventHandler<RejectedInvoiceDomainEvent>
{
    public override async Task Handle(RejectedInvoiceDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        var invoice = await invoices.GetById(domainEvent.InvoiceId, cancellationToken);
        var data = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["invoiceNumber"] = invoice.InvoiceNumberValue,
            ["electronicNcf"] = invoice.ElectronicNcf ?? string.Empty,
            ["error"] = domainEvent.Error ?? string.Empty,
        });
        foreach (var address in options.Value.StaffAddresses)
        {
            outboxEmails.Insert(OutboxEmail.Queue(address, EmailTemplateCode.StaffInvoiceRejected, EmailLanguage.Spanish, data));
        }
    }
}
