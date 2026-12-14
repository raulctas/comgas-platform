namespace Comgas.Domain.Invoices;

/// <summary>Factura o nota de crédito electrónica (e-CF tipo 34).</summary>
public enum InvoiceKind : byte
{
    Invoice = 1,
    CreditNote = 2,
}
