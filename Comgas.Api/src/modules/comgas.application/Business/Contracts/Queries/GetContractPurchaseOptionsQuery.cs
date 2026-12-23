using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Payments;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;

namespace Comgas.Application.Business.Contracts.Queries;

/// <summary>GET ~/contracts/{contractNumber}/purchase-options (HU-05): qué puede comprar un contrato de la cuenta del cliente.</summary>
public sealed record GetContractPurchaseOptionsQuery(string ContractNumber) : Query<ContractPurchaseOptionsDto>;

/// <summary>
/// 404 ContractNotFound si el número no existe, su dígito de control no cuadra o el contrato no es de la cuenta del
/// cliente; 409 ContractNotActive si el contrato no
/// puede comprar. La respuesta no lleva carné, teléfono, correo ni dirección.
/// </summary>
public sealed class GetContractPurchaseOptionsQueryHandler(
    IContractRepository contracts,
    ICylinderRepository cylinders,
    ICatalogReadRepository catalog,
    IPaymentGateway gateway,
    IUserContextProvider users)
    : QueryHandler<GetContractPurchaseOptionsQuery, ContractPurchaseOptionsDto>
{
    public override async Task<ContractPurchaseOptionsDto> Handle(GetContractPurchaseOptionsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var contract = ContractNumber.TryParse(query.ContractNumber, out var number)
            ? await contracts.FindByNumber(number, cancellationToken)
            : null;
        if (contract is null || contract.OwnerUserId != users.GetRequiredUserId())
        {
            throw new NotFoundException("Contract", query.ContractNumber, ComgasErrors.ContractNotFound);
        }

        contract.EnsureCanBuy();
        var location = await catalog.FindMunicipalityLocation(contract.MunicipalityId, cancellationToken)
            ?? throw new NotFoundException("Municipality", contract.MunicipalityId);
        var suggested = await catalog.SuggestPickupPoint(contract.MunicipalityId, contract.PreferredPickupPointId, cancellationToken);
        var products = await catalog.GetActiveProducts(cancellationToken);
        var held = await cylinders.CountHeldBy(contract.Id, cancellationToken);
        var options = products
            .Select(product => new PurchaseOptionDto(product.ProductId, product.Slug, product.Type, product.Price, ContractPurchaseRules.MaxItems(contract, product.Type, held)))
            .ToList();

        return new ContractPurchaseOptionsDto(
            contract.Number.Value,
            contract.Segment,
            contract.HolderMaskedName,
            location.MunicipalityId,
            location.MunicipalityName,
            location.ProvinceId,
            location.ProvinceName,
            suggested,
            held,
            options,
            gateway.IsAvailable);
    }
}
