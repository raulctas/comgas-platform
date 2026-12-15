using Comgas.Application.Business.Catalog;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain;
using Comgas.Domain.Contracts;

namespace Comgas.Application.Business.Contracts.Queries;

/// <summary>GET ~/contracts/{contractNumber}/purchase-options (HU-05): con solo el número, qué puede comprar.</summary>
public sealed record GetContractPurchaseOptionsQuery(string ContractNumber) : Query<ContractPurchaseOptionsDto>;

/// <summary>
/// 404 ContractNotFound si el número no existe o su dígito de control no cuadra; 409 ContractNotActive si el contrato no
/// puede comprar. La respuesta no lleva carné, teléfono, correo ni dirección.
/// </summary>
public sealed class GetContractPurchaseOptionsQueryHandler(IContractRepository contracts, ICatalogReadRepository catalog)
    : QueryHandler<GetContractPurchaseOptionsQuery, ContractPurchaseOptionsDto>
{
    /// <summary>Hasta que existan los cilindros (F2-11), ningún contrato tiene cilindros.</summary>
    private const int HeldCylinders = 0;

    public override async Task<ContractPurchaseOptionsDto> Handle(GetContractPurchaseOptionsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var contract = ContractNumber.TryParse(query.ContractNumber, out var number)
            ? await contracts.FindByNumber(number, cancellationToken)
            : null;
        if (contract is null)
        {
            throw new NotFoundException("Contract", query.ContractNumber, ComgasErrors.ContractNotFound);
        }

        contract.EnsureCanBuy();
        var location = await catalog.FindMunicipalityLocation(contract.MunicipalityId, cancellationToken)
            ?? throw new NotFoundException("Municipality", contract.MunicipalityId);
        var suggested = await catalog.SuggestPickupPoint(contract.MunicipalityId, contract.PreferredPickupPointId, cancellationToken);
        var products = await catalog.GetActiveProducts(cancellationToken);
        var options = products
            .Select(product => new PurchaseOptionDto(product.ProductId, product.Slug, product.Type, product.Price, ContractPurchaseRules.MaxItems(contract, product.Type, HeldCylinders)))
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
            HeldCylinders,
            options);
    }
}
