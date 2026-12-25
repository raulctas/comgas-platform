using System.Text.Json;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.Domain.Contracts;
using Comgas.Domain.Emails;
using Microsoft.Extensions.Options;

namespace Comgas.Application.Business.Contracts.Events;

/// <summary>commercial.contract_created a la Dirección Comercial de COMGAS SURL, en español, para preparar las entregas.</summary>
public sealed class QueueCommercialContractCopyWhenCreatedContractDomainEventHandler(
    IContractRepository contracts,
    IOutboxEmailRepository outboxEmails,
    IOptions<CommercialNotificationOptions> options) : DomainEventHandler<CreatedContractDomainEvent>
{
    public override async Task Handle(CreatedContractDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        var contract = await contracts.GetById(domainEvent.ContractId, cancellationToken);
        var data = new Dictionary<string, string>
        {
            ["contractNumber"] = contract.Number.Value,
            ["holderFullName"] = contract.HolderFullName,
            ["nationalId"] = contract.NationalId?.Value ?? string.Empty,
            ["phone"] = contract.Phone?.Value ?? string.Empty,
            ["email"] = contract.Email,
        };
        var templateData = JsonSerializer.Serialize(data);
        foreach (var address in options.Value.CommercialAddresses)
        {
            outboxEmails.Insert(OutboxEmail.Queue(address, EmailTemplateCode.CommercialContractCreated, EmailLanguage.Spanish, templateData));
        }
    }
}
