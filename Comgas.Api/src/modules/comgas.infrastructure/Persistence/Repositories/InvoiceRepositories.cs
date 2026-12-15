using System.Data;
using System.Globalization;
using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.Domain.Invoices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Comgas.Infrastructure.Persistence.Repositories;

public sealed class InvoiceRepository(ComgasDbContext context) : EfRepository<Invoice>(context), IInvoiceRepository
{

    public Task<Invoice?> FindInvoiceOfOrder(Guid orderId, CancellationToken cancellationToken) =>
        Set.FirstOrDefaultAsync(invoice => invoice.OrderId == orderId && invoice.Kind == InvoiceKind.Invoice, cancellationToken);

    public Task<Invoice?> FindByNumber(string invoiceNumber, CancellationToken cancellationToken) =>
        Set.FirstOrDefaultAsync(invoice => invoice.InvoiceNumberValue == invoiceNumber, cancellationToken);

    public async Task<decimal> GetCreditedAmount(Guid invoiceId, CancellationToken cancellationToken) =>
        await Set.Where(invoice => invoice.ReferencedInvoiceId == invoiceId).SumAsync(invoice => (decimal?)invoice.Total.Amount, cancellationToken) ?? 0;

    public async Task<IReadOnlyList<Invoice>> GetPendingDue(DateTime now, int maxCount, CancellationToken cancellationToken) =>
        await Set.Where(invoice => invoice.ElectronicStatus == ElectronicInvoiceStatus.Pending && invoice.ElectronicNextAttemptAt <= now)
            .OrderBy(invoice => invoice.ElectronicNextAttemptAt)
            .Take(maxCount)
            .ToListAsync(cancellationToken);
}

public sealed class InvoiceIssuerRepository(ComgasDbContext context) : EfRepository<InvoiceIssuer>(context), IInvoiceIssuerRepository
{
    public Task<InvoiceIssuer?> FindCurrent(CancellationToken cancellationToken) =>
        Set.FirstOrDefaultAsync(issuer => issuer.IsCurrent, cancellationToken);
}

/// <summary>
/// Como ContractNumberSequence, pero dentro de la transacción del pago: el bloqueo de fila dura hasta el commit, así que
/// dos pagos a la vez reciben correlativos seguidos, y si la transacción se deshace el número vuelve a quedar libre.
/// </summary>
public sealed class InvoiceNumberSequence(ComgasDbContext context) : IInvoiceNumberSequence
{
    public async Task<int> Next(string series, int year, CancellationToken cancellationToken)
    {
        var transaction = context.Database.CurrentTransaction
            ?? throw new InvalidOperationException("Invoice numbers are taken inside the unit of work transaction.");
        var connection = context.Database.GetDbConnection();
        await using var command = connection.CreateCommand();
        command.Transaction = transaction.GetDbTransaction();
        command.CommandText = """
            INSERT IGNORE INTO `InvoiceNumberSequences` (`Invoice_Series`, `Sequence_Year`, `Last_Value`) VALUES (@series, @year, 0);
            UPDATE `InvoiceNumberSequences` SET `Last_Value` = LAST_INSERT_ID(`Last_Value` + 1) WHERE `Invoice_Series` = @series AND `Sequence_Year` = @year;
            SELECT LAST_INSERT_ID();
            """;
        Add(command, "@series", series);
        Add(command, "@year", year);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
    }

    private static void Add(IDbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
