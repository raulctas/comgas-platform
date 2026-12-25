using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Payments;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;

namespace Comgas.Application.Business.Contracts.Queries;

/// <summary>
/// GET ~/purchase-options: qué puede comprar el cliente o, sin sesión, alguien que compra por primera vez. IsBusiness solo cuenta antes de la primera compra:
/// después manda su contrato.
/// </summary>
public sealed record GetPurchaseOptionsQuery(bool IsBusiness) : Query<PurchaseOptionsDto>;

/// <summary>409 ContractNotActive si el contrato del cliente está suspendido o de baja.</summary>
public sealed class GetPurchaseOptionsQueryHandler(
    IContractRepository contracts,
    ICylinderRepository cylinders,
    ICatalogReadRepository catalog,
    IPaymentGateway gateway,
    IUserContextProvider users) : QueryHandler<GetPurchaseOptionsQuery, PurchaseOptionsDto>
{
    public override async Task<PurchaseOptionsDto> Handle(GetPurchaseOptionsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var contract = users.UserId is { } userId ? await contracts.FindByOwner(userId, cancellationToken) : null;
        contract?.EnsureCanBuy();
        var segment = contract?.Segment ?? (query.IsBusiness ? CustomerSegment.Business : CustomerSegment.Family);
        var held = contract is null ? 0 : await cylinders.CountHeldBy(contract.Id, cancellationToken);
        var products = await catalog.GetActiveProducts(cancellationToken);
        return new PurchaseOptionsDto(
            segment,
            contract is not null,
            contract?.PreferredPickupPointId,
            contract?.PreferredContactId,
            held,
            [.. products.Select(product => new PurchaseOptionDto(product.ProductId, product.Slug, product.Type, product.Price, ContractPurchaseRules.MaxItems(segment, product.Type, held)))],
            gateway.IsAvailable);
    }
}
