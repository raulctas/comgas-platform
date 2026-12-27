using Comgas.Application.Business.Accounts.Management;
using Comgas.Application.Business.Orders.Management;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.Domain.Contracts;
using Comgas.Domain.Locations;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Infrastructure.Persistence.Repositories;

/// <summary>Clientes y equipo para el panel. Filtra, ordena y pagina en la base de datos.</summary>
public sealed class PeopleReadRepository(ComgasDbContext context) : IPeopleReadRepository
{
    /// <summary>Una lista y no un array: EF no traduce Contains sobre un array (lo toma como ReadOnlySpan).</summary>
    internal static readonly List<OrderStatus> ClosedStatuses = [OrderStatus.Delivered, OrderStatus.Cancelled, OrderStatus.Refunded];

    public async Task<PageDto<CustomerSummaryDto>> GetCustomers(GetCustomersQuery filter, IReadOnlyCollection<Guid>? pickupPointLimit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var contracts = context.Set<Contract>().AsNoTracking();
        var accounts = context.Set<User>().AsNoTracking().Where(user => user.Role == AccountRole.Customer);
        var holders = contracts.Where(contract => contract.OwnerUserId == null);

        var visibleOrders = context.Set<Order>().AsNoTracking();
        if (pickupPointLimit is not null)
        {
            visibleOrders = visibleOrders.Where(order => pickupPointLimit.Contains(order.PickupPointId));
            contracts = contracts.Where(contract => visibleOrders.Any(order => order.ContractId == contract.Id));
            accounts = accounts.Where(user => contracts.Any(contract => contract.OwnerUserId == user.Id));
            holders = contracts.Where(contract => contract.OwnerUserId == null);
        }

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

        if (filter.Status is { } status)
        {
            accounts = status switch
            {
                CustomerStatus.Active => accounts.Where(user => user.IsActive && user.PasswordHash != null && user.IsEmailConfirmed),
                CustomerStatus.Unconfirmed => accounts.Where(user => user.IsActive && user.PasswordHash != null && !user.IsEmailConfirmed),
                CustomerStatus.Invited => accounts.Where(user => user.IsActive && user.PasswordHash == null),
                CustomerStatus.Blocked => accounts.Where(user => !user.IsActive),
                _ => accounts.Where(user => false),
            };
            holders = holders.Where(contract => status == CustomerStatus.WithoutAccount);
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
        var orders = await visibleOrders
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
                return new CustomerSummaryDto(row.Id, CustomerStatus.WithoutAccount, holder.HolderFullName, holder.Email, holder.Phone?.Value, null, holder.LanguageCode, summaries);
            }

            var user = users[row.Id];
            return new CustomerSummaryDto(row.Id, StatusOf(user), user.FullName, user.Email, user.Phone ?? ofCustomer.FirstOrDefault()?.Contract.Phone?.Value, user.CountryId, user.LanguageCode, summaries);
        }).ToList();
        return new PageDto<CustomerSummaryDto>(filter.PageIndex, filter.PageSize, totalCount, items);
    }

    public async Task<IReadOnlyList<StaffMemberDto>> GetStaffMembers(CancellationToken cancellationToken) =>
        await context.Set<User>().AsNoTracking()
            .Where(user => user.Role != AccountRole.Customer)
            .OrderBy(user => user.FullName).ThenBy(user => user.Id)
            .Select(user => new StaffMemberDto(user.Id, user.Email, user.FullName, user.Role, user.IsActive, user.PasswordHash == null, user.IsTwoFactorEnabled, user.LastLoginAt,
                context.Set<PickupPoint>()
                    .Where(point => context.Set<ManagerPickupPoint>().Any(assigned => assigned.UserId == user.Id && assigned.PickupPointId == point.Id))
                    .OrderBy(point => point.Name)
                    .Select(point => new OrderPickupPointDto(point.Id, point.Name))
                    .ToList()))
            .ToListAsync(cancellationToken);

    public async Task<ContractOrdersCount> CountOrders(Guid contractId, CancellationToken cancellationToken)
    {
        var orders = context.Set<Order>().AsNoTracking().Where(order => order.ContractId == contractId);
        var total = await orders.CountAsync(cancellationToken);
        var pending = await orders.CountAsync(
            order => !ClosedStatuses.Contains(order.Status)
                || (order.Status == OrderStatus.Cancelled && context.Set<Payment>().Any(charge =>
                    charge.OrderId == order.Id
                    && charge.Kind == PaymentKind.Payment
                    && charge.Status == PaymentStatus.Succeeded
                    && charge.RefundedAmount < charge.Amount.Amount)),
            cancellationToken);
        return new ContractOrdersCount(total, pending);
    }

    /// <summary>La misma regla que el filtro de GetCustomers.</summary>
    private static CustomerStatus StatusOf(User user) =>
        !user.IsActive ? CustomerStatus.Blocked
        : user.IsInvitationPending ? CustomerStatus.Invited
        : user.IsEmailConfirmed ? CustomerStatus.Active
        : CustomerStatus.Unconfirmed;
}
