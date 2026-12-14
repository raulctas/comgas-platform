namespace Comgas.Domain.Invoices;

/// <summary>Estado de la factura electrónica ante la DGII.</summary>
public enum ElectronicInvoiceStatus : byte
{
    Pending = 1,
    Accepted = 2,
    AcceptedWithConditions = 3,
    Rejected = 4,
}
