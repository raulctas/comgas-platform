using System.Text.Json;
using Comgas.Application.Business.Catalog;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.Domain.Contracts;
using Comgas.Domain.Emails;
using Microsoft.Extensions.Options;

namespace Comgas.Application.Business.Contracts.Events;

/// <summary>contract.created al titular, en su idioma, con su número de contrato.</summary>
public sealed class QueueContractCreatedEmailWhenCreatedContractDomainEventHandler(IContractRepository contracts, IOutboxEmailRepository outboxEmails)
    : DomainEventHandler<CreatedContractDomainEvent>
{
    public override async Task Handle(CreatedContractDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        var contract = await contracts.GetById(domainEvent.ContractId, cancellationToken);
        var data = new Dictionary<string, string>
        {
            ["holderName"] = contract.HolderFullName,
            ["contractNumber"] = contract.Number.Value,
        };
        outboxEmails.Insert(OutboxEmail.Queue(contract.Email, EmailTemplateCode.ContractCreated, contract.LanguageCode, JsonSerializer.Serialize(data)));
    }
}

/// <summary>commercial.contract_created a la Dirección Comercial de COMGAS SURL, en español, para preparar las entregas.</summary>
public sealed class QueueCommercialContractCopyWhenCreatedContractDomainEventHandler(
    IContractRepository contracts,
    ICatalogReadRepository catalog,
    IOutboxEmailRepository outboxEmails,
    IOptions<CommercialNotificationOptions> options) : DomainEventHandler<CreatedContractDomainEvent>
{
    public override async Task Handle(CreatedContractDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        var contract = await contracts.GetById(domainEvent.ContractId, cancellationToken);
        var location = await catalog.FindMunicipalityLocation(contract.MunicipalityId, cancellationToken);
        var business = contract.Segment == CustomerSegment.Business;
        var data = new Dictionary<string, string>
        {
            ["contractNumber"] = contract.Number.Value,
            ["segment"] = business ? "Negocio" : "Familia",
            ["holderOrBusiness"] = business ? $"{contract.BusinessName} ({contract.HolderFullName})" : contract.HolderFullName,
            ["nationalIdOrTaxId"] = business && contract.TaxId is not null ? $"{contract.NationalId.Value} / NIT {contract.TaxId}" : contract.NationalId.Value,
            ["phone"] = contract.Phone.Value,
            ["email"] = contract.Email,
            ["municipality"] = location is null ? string.Empty : $"{location.MunicipalityName}, {location.ProvinceName}",
        };
        var templateData = JsonSerializer.Serialize(data);
        foreach (var address in options.Value.CommercialAddresses)
        {
            outboxEmails.Insert(OutboxEmail.Queue(address, EmailTemplateCode.CommercialContractCreated, EmailLanguage.Spanish, templateData));
        }
    }
}
