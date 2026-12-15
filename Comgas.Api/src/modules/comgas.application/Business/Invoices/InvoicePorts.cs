using Comgas.Domain.Invoices;

namespace Comgas.Application.Business.Invoices;

/// <summary>Proveedor de facturación electrónica ante la DGII (el falso, hasta tener RNC y contrato con uno real).</summary>
public interface IElectronicInvoiceProvider
{
    /// <summary>Envía la factura. Lanza ElectronicInvoiceProviderUnavailableException si no responde (se reintenta).</summary>
    Task<ElectronicInvoiceReceipt> Send(Invoice invoice, CancellationToken cancellationToken);
}

public sealed record ElectronicInvoiceReceipt(string ElectronicNcf, ElectronicInvoiceStatus Status, string? SecurityCode, DateTime? StampedAt, string? TrackId, string? Error);

public sealed class ElectronicInvoiceProviderUnavailableException(string message) : Exception(message);

/// <summary>Facturación (sección Invoices).</summary>
public sealed class InvoiceOptions
{
    public const string SectionName = "Invoices";

    /// <summary>Con emisor provisional solo se factura si se permite (desarrollo y pruebas).</summary>
    public bool AllowProvisionalIssuer { get; init; }

    /// <summary>Destinatarios de staff.invoice_rejected.</summary>
    public IList<string> StaffAddresses { get; init; } = [];
}
