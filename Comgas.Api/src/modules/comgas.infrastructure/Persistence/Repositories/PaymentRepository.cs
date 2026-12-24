using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.Domain.Payments;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Infrastructure.Persistence.Repositories;

public sealed class PaymentRepository(ComgasDbContext context) : EfRepository<Payment>(context), IPaymentRepository
{
    public async Task<IReadOnlyList<Payment>> GetCharges(Guid orderId, CancellationToken cancellationToken) =>
        await Set.Where(payment => payment.OrderId == orderId && payment.Kind == PaymentKind.Payment && payment.Status == PaymentStatus.Succeeded)
            .OrderByDescending(payment => payment.CompletedAt)
            .ToListAsync(cancellationToken);
}
