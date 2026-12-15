using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.Domain.Payments;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Infrastructure.Persistence.Repositories;

public sealed class PaymentRepository(ComgasDbContext context) : EfRepository<Payment>(context), IPaymentRepository
{
    public Task<string?> FindSucceededReference(Guid orderId, CancellationToken cancellationToken) =>
        Set.Where(payment => payment.OrderId == orderId && payment.Kind == PaymentKind.Payment && payment.Status == PaymentStatus.Succeeded)
            .Select(payment => payment.ProviderReference)
            .FirstOrDefaultAsync(cancellationToken);
}
