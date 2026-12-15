using System.Globalization;
using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain.Common;
using Comgas.Domain.Orders;

namespace Comgas.Domain.Invoices;

/// <summary>Número interno de factura: serie, año y correlativo sin huecos (F-2027-000123).</summary>
public sealed record InvoiceNumber(string Series, int Year, int Sequence)
{
    public string Value => string.Create(CultureInfo.InvariantCulture, $"{Series}-{Year}-{Sequence:D6}");

    public override string ToString() => Value;
}

/// <summary>
/// Factura electrónica de un pedido pagado (o nota de crédito, con F2-17). Copia los datos del emisor y del cliente al
/// emitirse: cambiar el emisor después no la altera. No se borra; tras emitirse solo cambian los datos electrónicos.
/// </summary>
public sealed class Invoice : AggregateRoot
{
    public const int MaxElectronicAttempts = 10;

    /// <summary>Para EF Core.</summary>
    private Invoice()
    {
        InvoiceSeries = string.Empty;
        IssuerLegalName = string.Empty;
        IssuerTaxId = string.Empty;
        ServiceProviderName = string.Empty;
        IssuerAddress = string.Empty;
        CustomerName = string.Empty;
        CustomerEmail = string.Empty;
        ContractNumber = string.Empty;
        ElectronicType = string.Empty;
        Subtotal = Money.Dollars(0);
        Tax = Money.Dollars(0);
        Total = Money.Dollars(0);
    }

    private readonly List<InvoiceLine> _lines = [];

    public InvoiceKind Kind { get; private set; }

    public Guid? ReferencedInvoiceId { get; private set; }

    public string InvoiceNumberValue { get; private set; } = string.Empty;

    public string InvoiceSeries { get; private set; }

    public int InvoiceYear { get; private set; }

    public int InvoiceSequence { get; private set; }

    public Guid OrderId { get; private set; }

    public DateTime IssuedAt { get; private set; }

    public string IssuerLegalName { get; private set; }

    public string IssuerTaxId { get; private set; }

    public string ServiceProviderName { get; private set; }

    public string IssuerAddress { get; private set; }

    public string CustomerName { get; private set; }

    public string CustomerEmail { get; private set; }

    public string ContractNumber { get; private set; }

    public string? CustomerTaxId { get; private set; }

    public Money Subtotal { get; private set; }

    public Money Tax { get; private set; }

    public Money Total { get; private set; }

    public string ElectronicType { get; private set; }

    public string? ElectronicNcf { get; private set; }

    public ElectronicInvoiceStatus ElectronicStatus { get; private set; }

    public string? SecurityCode { get; private set; }

    public DateTime? StampedAt { get; private set; }

    public string? ProviderTrackId { get; private set; }

    public int ElectronicAttemptsQuantity { get; private set; }

    public string? ElectronicLastError { get; private set; }

    /// <summary>Cuándo toca el siguiente envío al proveedor (espera creciente tras cada error).</summary>
    public DateTime? ElectronicNextAttemptAt { get; private set; }

    public string? CorrelationId { get; private set; }

    public IReadOnlyList<InvoiceLine> Lines => _lines;

    public InvoiceNumber Number => new(InvoiceSeries, InvoiceYear, InvoiceSequence);

    /// <summary>La factura de un pedido pagado, en Pending para que el worker la envíe a la DGII.</summary>
    public static Invoice IssueFor(Order order, string contractNumber, InvoiceNumber number, InvoiceIssuer issuer, DateTime issuedAt, string? correlationId = null)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(number);
        ArgumentNullException.ThrowIfNull(issuer);
        ArgumentException.ThrowIfNullOrWhiteSpace(contractNumber);
        if (order.Status == OrderStatus.Placed)
        {
            throw new ConflictException(ComgasErrors.OrderInvalidStatusTransition, "Only paid orders are invoiced.");
        }

        var invoice = Create(InvoiceKind.Invoice, null, order.Id, number, issuer, issuedAt, correlationId);
        invoice.CustomerName = order.Payer.FullName;
        invoice.CustomerEmail = order.Payer.Email;
        invoice.ContractNumber = contractNumber;
        foreach (var line in order.Lines)
        {
            invoice._lines.Add(new InvoiceLine(invoice.Id, line.ProductName, line.ItemsQuantity, line.UnitPriceAmount, line.LineTotalAmount));
        }

        // Servicio exportado desde Zona Franca: sin ITBIS.
        invoice.Subtotal = order.Subtotal;
        invoice.Tax = new Money(0, order.Total.CurrencyId);
        invoice.Total = order.Total;
        return invoice;
    }

    /// <summary>
    /// Nota de crédito electrónica (e-CF tipo 34) por un reembolso: serie NC, referencia la factura y nunca supera lo que
    /// queda sin abonar de ella (CreditNoteExceedsInvoice).
    /// </summary>
    public static Invoice IssueCreditNoteFor(Invoice invoice, Money refundAmount, decimal alreadyCreditedAmount, InvoiceNumber number, InvoiceIssuer issuer, DateTime issuedAt, string? correlationId = null)
    {
        ArgumentNullException.ThrowIfNull(invoice);
        ArgumentNullException.ThrowIfNull(refundAmount);
        ArgumentNullException.ThrowIfNull(number);
        ArgumentNullException.ThrowIfNull(issuer);
        if (invoice.Kind != InvoiceKind.Invoice)
        {
            throw new ArgumentException("A credit note references an invoice.", nameof(invoice));
        }

        if (refundAmount.Amount <= 0 || refundAmount.CurrencyId != invoice.Total.CurrencyId ||
            refundAmount.Amount > invoice.Total.Amount - alreadyCreditedAmount)
        {
            throw new ComgasException(
                ComgasErrors.CreditNoteExceedsInvoice,
                "The credit note cannot exceed what is left of the invoice.",
                new Dictionary<string, object?> { ["available"] = invoice.Total.Amount - alreadyCreditedAmount });
        }

        var note = Create(InvoiceKind.CreditNote, invoice.Id, invoice.OrderId, number, issuer, issuedAt, correlationId);
        note.CustomerName = invoice.CustomerName;
        note.CustomerEmail = invoice.CustomerEmail;
        note.ContractNumber = invoice.ContractNumber;
        note.CustomerTaxId = invoice.CustomerTaxId;
        note.ElectronicType = "34";
        note._lines.Add(new InvoiceLine(note.Id, $"Refund {invoice.InvoiceNumberValue}", 1, refundAmount.Amount, refundAmount.Amount));
        note.Subtotal = refundAmount;
        note.Tax = new Money(0, refundAmount.CurrencyId);
        note.Total = refundAmount;
        return note;
    }

    /// <summary>Aceptada por la DGII: ya se puede descargar y enviar.</summary>
    public bool IsAccepted => ElectronicStatus is ElectronicInvoiceStatus.Accepted or ElectronicInvoiceStatus.AcceptedWithConditions;

    internal static Invoice Create(InvoiceKind kind, Guid? referencedInvoiceId, Guid orderId, InvoiceNumber number, InvoiceIssuer issuer, DateTime issuedAt, string? correlationId) =>
        new()
        {
            Kind = kind,
            ReferencedInvoiceId = referencedInvoiceId,
            InvoiceNumberValue = number.Value,
            InvoiceSeries = number.Series,
            InvoiceYear = number.Year,
            InvoiceSequence = number.Sequence,
            OrderId = orderId,
            IssuedAt = issuedAt,
            IssuerLegalName = issuer.LegalName,
            IssuerTaxId = issuer.TaxId,
            ServiceProviderName = issuer.ServiceProviderName,
            IssuerAddress = issuer.Address,
            ElectronicType = issuer.ElectronicType,
            ElectronicStatus = ElectronicInvoiceStatus.Pending,
            ElectronicNextAttemptAt = issuedAt,
            CorrelationId = correlationId,
        };

    /// <summary>
    /// Respuesta de la DGII a través del proveedor. Aceptada (o con condiciones) publica AcceptedInvoiceDomainEvent
    /// (order.invoice_issued); rechazada, RejectedInvoiceDomainEvent (staff.invoice_rejected).
    /// </summary>
    public void RegisterElectronicReceipt(string eNcf, ElectronicInvoiceStatus status, string? securityCode, DateTime? stampedAt, string? trackId, string? error, DateTime at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eNcf);
        if (status == ElectronicInvoiceStatus.Pending)
        {
            throw new ArgumentOutOfRangeException(nameof(status), "The receipt must be final.");
        }

        ElectronicNcf = eNcf;
        ElectronicStatus = status;
        SecurityCode = securityCode;
        StampedAt = stampedAt;
        ProviderTrackId = trackId;
        ElectronicAttemptsQuantity++;
        ElectronicLastError = error;
        ElectronicNextAttemptAt = null;
        AddDomainEvent(status == ElectronicInvoiceStatus.Rejected
            ? new RejectedInvoiceDomainEvent(Id, error, at)
            : new AcceptedInvoiceDomainEvent(Id, at));
    }

    /// <summary>El proveedor no respondió: sigue en Pending y se reintenta con espera creciente (1, 2, 4… hasta 60 min).</summary>
    public void RegisterElectronicFailure(string error, DateTime at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        ElectronicAttemptsQuantity++;
        ElectronicLastError = error.Length > 500 ? error[..500] : error;
        var minutes = Math.Min(60, 1 << Math.Min(ElectronicAttemptsQuantity - 1, 6));
        ElectronicNextAttemptAt = ElectronicAttemptsQuantity >= MaxElectronicAttempts ? null : at.AddMinutes(minutes);
    }

    /// <summary>Reenvío manual (RetryElectronicInvoiceCommand) de una pendiente con error o rechazada; nunca cambia importes.</summary>
    public void RetryElectronic(DateTime at)
    {
        if (ElectronicStatus is ElectronicInvoiceStatus.Accepted or ElectronicInvoiceStatus.AcceptedWithConditions)
        {
            throw new ConflictException(ComgasErrors.InvoiceAlreadyIssued, "The invoice is already accepted.");
        }

        ElectronicStatus = ElectronicInvoiceStatus.Pending;
        ElectronicAttemptsQuantity = 0;
        ElectronicNextAttemptAt = at;
    }

    public override void Delete() =>
        throw new ComgasException(ComgasErrorType.EntityCannotBeDeleted, "Invoices are never deleted: issue a credit note.");

    protected override IEnumerable<IEntity> GetChildEntities() => _lines;
}

public sealed class InvoiceLine : Entity
{
    /// <summary>Para EF Core.</summary>
    private InvoiceLine()
    {
        Description = string.Empty;
    }

    internal InvoiceLine(Guid invoiceId, string description, int itemsQuantity, decimal unitPriceAmount, decimal lineTotalAmount)
    {
        InvoiceId = invoiceId;
        Description = description;
        ItemsQuantity = itemsQuantity;
        UnitPriceAmount = unitPriceAmount;
        LineTotalAmount = lineTotalAmount;
    }

    public Guid InvoiceId { get; private set; }

    public string Description { get; private set; }

    public int ItemsQuantity { get; private set; }

    public decimal UnitPriceAmount { get; private set; }

    public decimal LineTotalAmount { get; private set; }
}

/// <summary>
/// Datos fiscales de ENERGY &amp; COMGAS SRL. Solo una fila es la vigente; cambiar el emisor crea otra (las facturas ya
/// emitidas guardan su copia). Mientras sea provisional (sin RNC), solo se factura en desarrollo y pruebas.
/// </summary>
public sealed class InvoiceIssuer : AggregateRoot
{
    public const string DefaultElectronicType = "32";

    /// <summary>Para EF Core.</summary>
    private InvoiceIssuer()
    {
        LegalName = TaxId = ElectronicType = ServiceProviderName = Address = CountryId = Email = Phone = InvoiceSeries = CreditNoteSeries = string.Empty;
    }

    public string LegalName { get; private set; }

    public string TaxId { get; private set; }

    public string ElectronicType { get; private set; }

    public string ServiceProviderName { get; private set; }

    public string Address { get; private set; }

    public string CountryId { get; private set; }

    public string Email { get; private set; }

    public string Phone { get; private set; }

    public string InvoiceSeries { get; private set; }

    public string CreditNoteSeries { get; private set; }

    public string? LegalText { get; private set; }

    public bool IsProvisional { get; private set; }

    public bool IsCurrent { get; private set; }

    public static InvoiceIssuer Create(InvoiceIssuerData data, bool isProvisional, Guid? id = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentException.ThrowIfNullOrWhiteSpace(data.LegalName);
        ArgumentException.ThrowIfNullOrWhiteSpace(data.InvoiceSeries);
        ArgumentException.ThrowIfNullOrWhiteSpace(data.CreditNoteSeries);
        return new InvoiceIssuer
        {
            Id = id ?? Guid.CreateVersion7(),
            LegalName = data.LegalName.Trim(),
            TaxId = data.TaxId?.Trim() ?? string.Empty,
            ElectronicType = string.IsNullOrWhiteSpace(data.ElectronicType) ? DefaultElectronicType : data.ElectronicType.Trim(),
            ServiceProviderName = data.ServiceProviderName.Trim(),
            Address = data.Address.Trim(),
            CountryId = data.CountryId,
            Email = data.Email.Trim(),
            Phone = data.Phone.Trim(),
            InvoiceSeries = data.InvoiceSeries.Trim().ToUpperInvariant(),
            CreditNoteSeries = data.CreditNoteSeries.Trim().ToUpperInvariant(),
            LegalText = string.IsNullOrWhiteSpace(data.LegalText) ? null : data.LegalText.Trim(),
            IsProvisional = isProvisional || string.IsNullOrWhiteSpace(data.TaxId),
            IsCurrent = true,
        };
    }

    /// <summary>Deja de ser la vigente al crear otra.</summary>
    public void Retire() => IsCurrent = false;
}

public sealed record InvoiceIssuerData(
    string LegalName,
    string? TaxId,
    string? ElectronicType,
    string ServiceProviderName,
    string Address,
    string CountryId,
    string Email,
    string Phone,
    string InvoiceSeries,
    string CreditNoteSeries,
    string? LegalText);

public sealed record AcceptedInvoiceDomainEvent(Guid InvoiceId, DateTime OccurredAt) : BuildingBlocks.Domain.Events.DomainEvent(OccurredAt);

public sealed record RejectedInvoiceDomainEvent(Guid InvoiceId, string? Error, DateTime OccurredAt) : BuildingBlocks.Domain.Events.DomainEvent(OccurredAt);

public interface IInvoiceRepository : BuildingBlocks.Domain.Persistence.IRepository<Invoice>
{
    Task<Invoice?> FindInvoiceOfOrder(Guid orderId, CancellationToken cancellationToken);

    Task<Invoice?> FindByNumber(string invoiceNumber, CancellationToken cancellationToken);

    /// <summary>Suma de las notas de crédito de una factura.</summary>
    Task<decimal> GetCreditedAmount(Guid invoiceId, CancellationToken cancellationToken);

    /// <summary>Pending con el siguiente intento vencido, las más antiguas primero.</summary>
    Task<IReadOnlyList<Invoice>> GetPendingDue(DateTime now, int maxCount, CancellationToken cancellationToken);
}

public interface IInvoiceIssuerRepository : BuildingBlocks.Domain.Persistence.IRepository<InvoiceIssuer>
{
    Task<InvoiceIssuer?> FindCurrent(CancellationToken cancellationToken);
}

/// <summary>Siguiente correlativo de una serie y año, dentro de la transacción en curso: sin huecos ni repetidos.</summary>
public interface IInvoiceNumberSequence
{
    Task<int> Next(string series, int year, CancellationToken cancellationToken);
}
