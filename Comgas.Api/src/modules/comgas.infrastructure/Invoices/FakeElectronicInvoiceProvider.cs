using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Comgas.Application.Business.Invoices;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Invoices;

namespace Comgas.Infrastructure.Invoices;

/// <summary>
/// Proveedor falso: acepta todo con un e-NCF E{tipo}{correlativo} y un código de seguridad derivado del número. Para
/// probar los otros caminos, un cliente cuyo nombre contiene "RECHAZAR" se rechaza y uno con "SINRED" no responde.
/// </summary>
public sealed class FakeElectronicInvoiceProvider(IDateTimeProvider clock) : IElectronicInvoiceProvider
{
    public Task<ElectronicInvoiceReceipt> Send(Invoice invoice, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(invoice);
        if (invoice.CustomerName.Contains("SINRED", StringComparison.OrdinalIgnoreCase))
        {
            throw new ElectronicInvoiceProviderUnavailableException("Fake provider: no response.");
        }

        var type = invoice.Kind == InvoiceKind.CreditNote ? "34" : invoice.ElectronicType;
        var eNcf = string.Create(CultureInfo.InvariantCulture, $"E{type}{invoice.InvoiceYear % 100:D2}{invoice.InvoiceSequence:D8}");
        var securityCode = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(invoice.InvoiceNumberValue)))[..6];
        var receipt = invoice.CustomerName.Contains("RECHAZAR", StringComparison.OrdinalIgnoreCase)
            ? new ElectronicInvoiceReceipt(eNcf, ElectronicInvoiceStatus.Rejected, null, null, $"fake-{invoice.Id:N}", "Fake provider: rejected.")
            : new ElectronicInvoiceReceipt(eNcf, ElectronicInvoiceStatus.Accepted, securityCode, clock.UtcNow, $"fake-{invoice.Id:N}", null);
        return Task.FromResult(receipt);
    }
}
