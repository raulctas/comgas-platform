using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Sales;

namespace Comgas.Infrastructure.Persistence.Development;

/// <summary>Cupos de ejemplo, para poder comprar en local. Se cargan después de los puntos; en los servidores los pone la dirección.</summary>
public sealed class DevelopmentSalesQuotas(IUnitOfWork unitOfWork, IPickupPointRepository pickupPoints, ISalesQuotaRepository quotas) : IDevelopmentData
{
    public const int Quantity = 1000;

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        foreach (var point in await pickupPoints.GetAll(cancellationToken))
        {
            foreach (var productId in point.AvailableProductIds)
            {
                if (await quotas.FindBy(point.Id, productId, cancellationToken) is null)
                {
                    quotas.Insert(new SalesQuota(point.Id, productId, Quantity));
                }
            }
        }

        await unitOfWork.CommitAsync(cancellationToken);
    }
}
