using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Infrastructure.Persistence.Repositories;

public sealed class UserRepository(ComgasDbContext context) : EfRepository<User>(context), IUserRepository
{
    protected override IQueryable<User> Query => Set.Include("_pickupPoints");

    public Task<User?> FindByEmail(string email, CancellationToken cancellationToken) =>
        Query.FirstOrDefaultAsync(user => user.Email == email, cancellationToken);

    public Task<bool> AnyAdministrator(CancellationToken cancellationToken) =>
        Set.AnyAsync(user => user.Role == AccountRole.Administrator, cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, string>> GetNames(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        await Set.IgnoreQueryFilters().Where(user => ids.Contains(user.Id)).ToDictionaryAsync(user => user.Id, user => user.FullName, cancellationToken);
}

public sealed class UserSessionRepository(ComgasDbContext context) : EfRepository<UserSession>(context), IUserSessionRepository
{
    public Task<UserSession?> FindByKeyHash(string sessionKeyHash, CancellationToken cancellationToken) =>
        Set.FirstOrDefaultAsync(session => session.SessionKeyHash == sessionKeyHash, cancellationToken);

    public async Task<IReadOnlyList<UserSession>> GetOfUser(Guid userId, CancellationToken cancellationToken) =>
        await Set.Where(session => session.UserId == userId).ToListAsync(cancellationToken);
}
