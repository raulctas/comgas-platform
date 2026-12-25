using Comgas.Application.Business.Accounts.Management;
using Comgas.Domain.Contracts;
using Comgas.Domain.Locations;
using Comgas.Domain.Orders;
using Comgas.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Infrastructure.Persistence.Repositories;

/// <summary>Clientes y equipo para el panel. Filtra, ordena y pagina en la base de datos.</summary>
public sealed class PeopleReadRepository(ComgasDbContext context) : IPeopleReadRepository
{
    /// <summary>Una lista y no un array: EF no traduce Contains sobre un array (lo toma como ReadOnlySpan).</summary>
    internal static readonly List<OrderStatus> ClosedStatuses = [OrderStatus.Delivered, OrderStatus.Cancelled, OrderStatus.Refunded];

    public async Task<CustomerSummaryPageDto> GetCustomers(GetCustomersQuery filter, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var contracts = context.Set<Contract>().AsNoTracking();
        var accounts = context.Set<User>().AsNoTracking().Where(user => user.Role == AccountRole.Customer);
        var holders = contracts.Where(contract => contract.OwnerUserId == null);

        var search = filter.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var number = ContractNumber.TryParse(search, out var parsed) ? parsed : null;
            // El teléfono del contrato es un objeto de valor: se compara la columna como texto.
            var matching = contracts.Where(contract =>
                contract.Number == number
                || contract.HolderFullName.Contains(search)
                || contract.Email.Contains(search)
                || ((string)(object)contract.Phone!).Contains(search));
            accounts = accounts.Where(user =>
                user.FullName.Contains(search)
                || user.Email.Contains(search)
                || user.Phone!.Contains(search)
                || matching.Any(contract => contract.OwnerUserId == user.Id));
            holders = matching.Where(contract => contract.OwnerUserId == null);
        }

        var rows = accounts.Select(user => new { user.Id, Name = user.FullName, HasAccount = true })
            .Concat(holders.Select(contract => new { contract.Id, Name = contract.HolderFullName, HasAccount = false }));
        var totalCount = await rows.CountAsync(cancellationToken);
        var page = await rows.OrderBy(row => row.Name).ThenBy(row => row.Id)
            .Skip(filter.PageIndex * filter.PageSize).Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        var ids = page.Select(row => row.Id).ToList();
        var users = await context.Set<User>().AsNoTracking().Where(user => ids.Contains(user.Id)).ToDictionaryAsync(user => user.Id, cancellationToken);
        var owned = await (
            from contract in contracts
            join municipality in context.Set<Municipality>().AsNoTracking() on contract.MunicipalityId equals (Guid?)municipality.Id into municipalities
            from municipality in municipalities.DefaultIfEmpty()
            where ids.Contains(contract.Id) || ids.Contains(contract.OwnerUserId!.Value)
            orderby contract.CreatedAt
            select new { Contract = contract, MunicipalityName = municipality!.Name }).ToListAsync(cancellationToken);
        var contractIds = owned.Select(item => item.Contract.Id).ToList();
        var orders = await context.Set<Order>().AsNoTracking()
            .Where(order => contractIds.Contains(order.ContractId))
            .GroupBy(order => order.ContractId)
            .Select(group => new { ContractId = group.Key, Total = group.Count(), Open = group.Count(order => !ClosedStatuses.Contains(order.Status)) })
            .ToDictionaryAsync(item => item.ContractId, cancellationToken);

        var items = page.Select(row =>
        {
            var ofCustomer = owned.Where(item => (item.Contract.OwnerUserId ?? item.Contract.Id) == row.Id).ToList();
            var summaries = ofCustomer.Select(item =>
            {
                var count = orders.GetValueOrDefault(item.Contract.Id);
                return new CustomerContractDto(item.Contract.Number.Value, item.Contract.Status, item.MunicipalityName, count?.Total ?? 0, count?.Open ?? 0);
            }).ToList();
            if (!row.HasAccount)
            {
                var holder = ofCustomer[0].Contract;
                return new CustomerSummaryDto(row.Id, false, false, holder.HolderFullName, holder.Email, holder.Phone?.Value, summaries);
            }

            var user = users[row.Id];
            return new CustomerSummaryDto(row.Id, true, user.IsEmailConfirmed, user.FullName, user.Email, user.Phone ?? ofCustomer.FirstOrDefault()?.Contract.Phone?.Value, summaries);
        }).ToList();
        return new CustomerSummaryPageDto(filter.PageIndex, totalCount, (totalCount + filter.PageSize - 1) / filter.PageSize, items);
    }

    public async Task<IReadOnlyList<StaffMemberDto>> GetStaffMembers(CancellationToken cancellationToken) =>
        await context.Set<User>().AsNoTracking()
            .Where(user => user.Role != AccountRole.Customer)
            .OrderBy(user => user.FullName).ThenBy(user => user.Id)
            .Select(user => new StaffMemberDto(user.Id, user.Email, user.FullName, user.Role, user.IsActive, user.PasswordHash == null, user.IsTwoFactorEnabled, user.LastLoginAt))
            .ToListAsync(cancellationToken);
}
