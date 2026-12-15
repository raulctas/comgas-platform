using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.Domain.Emails;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Infrastructure.Persistence.Repositories;

public sealed class OutboxEmailRepository(ComgasDbContext context) : EfRepository<OutboxEmail>(context), IOutboxEmailRepository
{
    public async Task<IReadOnlyList<OutboxEmail>> GetReadyToSend(DateTime now, int maxCount, CancellationToken cancellationToken) =>
        await Set
            .Where(email => email.Status == OutboxEmailStatus.Pending && (email.NextAttemptAt == null || email.NextAttemptAt <= now))
            .OrderBy(email => email.CreatedAt)
            .Take(maxCount)
            .ToListAsync(cancellationToken);
}
