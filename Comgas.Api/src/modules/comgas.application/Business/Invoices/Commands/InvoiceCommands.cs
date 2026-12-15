using System.ComponentModel.DataAnnotations;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Invoices;

namespace Comgas.Application.Business.Invoices.Commands;

/// <summary>ElectronicInvoicesWorker, cada minuto: envía las facturas Pending al proveedor, de una en una.</summary>
public sealed record SendPendingElectronicInvoicesCommand : Command<SendPendingElectronicInvoicesResult>
{
    public int BatchSize { get; init; } = 20;
}

public sealed record SendPendingElectronicInvoicesResult(int Accepted, int Rejected, int Failed);

public sealed class SendPendingElectronicInvoicesCommandHandler(IUnitOfWork unitOfWork, IInvoiceRepository invoices, IElectronicInvoiceProvider provider, IDateTimeProvider clock)
    : CommandHandler<SendPendingElectronicInvoicesCommand, SendPendingElectronicInvoicesResult>(unitOfWork)
{
    public override async Task<SendPendingElectronicInvoicesResult> Handle(SendPendingElectronicInvoicesCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        int accepted = 0, rejected = 0, failed = 0;
        foreach (var invoice in await invoices.GetPendingDue(clock.UtcNow, command.BatchSize, cancellationToken))
        {
            try
            {
                var receipt = await provider.Send(invoice, cancellationToken);
                invoice.RegisterElectronicReceipt(receipt.ElectronicNcf, receipt.Status, receipt.SecurityCode, receipt.StampedAt, receipt.TrackId, receipt.Error, clock.UtcNow);
                if (receipt.Status == ElectronicInvoiceStatus.Rejected)
                {
                    rejected++;
                }
                else
                {
                    accepted++;
                }
            }
            catch (ElectronicInvoiceProviderUnavailableException exception)
            {
                invoice.RegisterElectronicFailure(exception.Message, clock.UtcNow);
                failed++;
            }

            // Una factura por transacción: el e-NCF que ya asignó la DGII no se pierde si falla la siguiente.
            await UnitOfWork.CommitAsync(cancellationToken);
        }

        return new SendPendingElectronicInvoicesResult(accepted, rejected, failed);
    }
}

/// <summary>POST ~/management/invoices/{id}/electronic-retries: reenvía una pendiente con error o una rechazada.</summary>
public sealed record RetryElectronicInvoiceCommand(Guid InvoiceId) : Command;

public sealed class RetryElectronicInvoiceCommandHandler(IUnitOfWork unitOfWork, IInvoiceRepository invoices, IDateTimeProvider clock)
    : CommandHandler<RetryElectronicInvoiceCommand>(unitOfWork)
{
    public override async Task Handle(RetryElectronicInvoiceCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var invoice = await invoices.GetById(command.InvoiceId, cancellationToken);
        invoice.RetryElectronic(clock.UtcNow);
        await UnitOfWork.CommitAsync(cancellationToken);
    }
}

/// <summary>PUT ~/management/invoice-issuer: el emisor de las facturas nuevas. Las ya emitidas no cambian.</summary>
public sealed record UpdateInvoiceIssuerCommand : Command
{
    [Required, MaxLength(200)]
    public required string LegalName { get; init; }

    [Required, RegularExpression("^[0-9]{9}([0-9]{2})?$")]
    public required string TaxId { get; init; }

    [MaxLength(2)]
    public string? ElectronicType { get; init; }

    [Required, MaxLength(200)]
    public required string ServiceProviderName { get; init; }

    [Required, MaxLength(300)]
    public required string Address { get; init; }

    [Required, StringLength(2, MinimumLength = 2)]
    public required string CountryId { get; init; }

    [Required, EmailAddress, MaxLength(254)]
    public required string Email { get; init; }

    [Required, MaxLength(20)]
    public required string Phone { get; init; }

    [Required, RegularExpression("^[A-Z]{1,4}$")]
    public required string InvoiceSeries { get; init; }

    [Required, RegularExpression("^[A-Z]{1,4}$")]
    public required string CreditNoteSeries { get; init; }

    [MaxLength(1000)]
    public string? LegalText { get; init; }
}

public sealed class UpdateInvoiceIssuerCommandHandler(IUnitOfWork unitOfWork, IInvoiceIssuerRepository issuers)
    : CommandHandler<UpdateInvoiceIssuerCommand>(unitOfWork)
{
    public override async Task Handle(UpdateInvoiceIssuerCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        (await issuers.FindCurrent(cancellationToken))?.Retire();
        issuers.Insert(InvoiceIssuer.Create(
            new InvoiceIssuerData(command.LegalName, command.TaxId, command.ElectronicType, command.ServiceProviderName, command.Address,
                command.CountryId, command.Email, command.Phone, command.InvoiceSeries, command.CreditNoteSeries, command.LegalText),
            isProvisional: false));
        await UnitOfWork.CommitAsync(cancellationToken);
    }
}
