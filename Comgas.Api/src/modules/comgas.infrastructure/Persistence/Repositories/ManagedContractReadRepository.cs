using Comgas.Application.Business.Contracts.Management;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;
using Comgas.Domain.Locations;
using Comgas.Domain.Orders;
using Comgas.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Comgas.Infrastructure.Persistence.Repositories;

/// <summary>La ficha de un contrato en el panel, con sus cambios.</summary>
public sealed class ManagedContractReadRepository(ComgasDbContext context) : IManagedContractReadRepository
{
    public async Task<ManagedContractDto?> Find(ContractNumber number, CancellationToken cancellationToken)
    {
        var row = await (
            from contract in context.Set<Contract>().AsNoTracking()
            join municipality in context.Set<Municipality>().AsNoTracking() on contract.MunicipalityId equals (Guid?)municipality.Id into municipalities
            from municipality in municipalities.DefaultIfEmpty()
            join province in context.Set<Province>().AsNoTracking() on municipality.ProvinceId equals province.Id into provinces
            from province in provinces.DefaultIfEmpty()
            where contract.Number == number
            select new
            {
                Contract = contract,
                MunicipalityName = municipality!.Name,
                ProvinceId = (Guid?)province!.Id,
                ProvinceName = province.Name,
                AccountEmail = context.Set<User>().Where(user => user.Id == contract.OwnerUserId).Select(user => user.Email).FirstOrDefault(),
                HeldCylinders = context.Set<Cylinder>().Count(cylinder => cylinder.ContractId == contract.Id),
                Orders = context.Set<Order>().Count(order => order.ContractId == contract.Id),
                OpenOrders = context.Set<Order>().Count(order => order.ContractId == contract.Id && !PeopleReadRepository.ClosedStatuses.Contains(order.Status)),
            }).FirstOrDefaultAsync(cancellationToken);
        if (row is null)
        {
            return null;
        }

        var changes = await (
            from change in context.Set<ContractChange>().AsNoTracking()
            join user in context.Set<User>().AsNoTracking() on change.CreatedBy equals (Guid?)user.Id into authors
            from author in authors.DefaultIfEmpty()
            where change.ContractId == row.Contract.Id
            orderby change.CreatedAt descending, change.Id descending
            select new { Change = change, AuthorName = author!.FullName }).ToListAsync(cancellationToken);
        var item = row.Contract;
        return new ManagedContractDto(
            item.Number.Value,
            item.Status,
            item.Segment,
            item.BusinessType,
            item.BusinessName,
            item.TaxId,
            item.HolderFullName,
            item.NationalId?.Value,
            item.Phone?.Value,
            item.Email,
            row.ProvinceId,
            row.ProvinceName,
            item.MunicipalityId,
            row.MunicipalityName,
            item.Address,
            item.LanguageCode,
            item.CreatedAt,
            row.AccountEmail,
            row.HeldCylinders,
            row.Orders,
            row.OpenOrders,
            [.. changes.Select(entry => new ContractChangeDto(
                entry.Change.Id,
                entry.Change.CreatedAt,
                entry.AuthorName,
                entry.Change.StatusTo,
                entry.Change.ChangedFields?.Split(',') ?? [],
                entry.Change.Note))],
            item.RowVersion);
    }
}
