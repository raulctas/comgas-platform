using System.ComponentModel.DataAnnotations;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.Domain.Contracts;
using Comgas.Domain.Users;

namespace Comgas.Application.Business.Accounts.Management;

/// <summary>
/// GET ~/management/customers: los clientes por nombre. Un cliente es una cuenta con sus contratos, o el titular de un
/// contrato que no está en ninguna cuenta. Mientras no se guarde qué gestor lleva a cada cliente, todos los gestores ven
/// a todos, igual que los pedidos.
/// </summary>
public sealed record GetCustomersQuery : Query<CustomerSummaryPageDto>
{
    /// <summary>Nombre, correo, teléfono o número de contrato completo.</summary>
    [StringLength(60)]
    public string? Search { get; init; }

    [Range(0, int.MaxValue)]
    public int PageIndex { get; init; }

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;
}

/// <summary>GET ~/management/staff-members: gestores y administradores, por nombre.</summary>
public sealed record GetStaffMembersQuery : Query<IReadOnlyList<StaffMemberDto>>;

public sealed record CustomerContractDto(string ContractNumber, ContractStatus Status, string? MunicipalityName, int OrdersQuantity, int OpenOrdersQuantity);

/// <summary>CustomerId es el de la cuenta o, sin cuenta (HasAccount: false), el del contrato.</summary>
public sealed record CustomerSummaryDto(
    Guid CustomerId,
    bool HasAccount,
    bool IsEmailConfirmed,
    string FullName,
    string Email,
    string? Phone,
    IReadOnlyList<CustomerContractDto> Contracts);

public sealed record CustomerSummaryPageDto(int PageIndex, int TotalCount, int TotalPages, IReadOnlyList<CustomerSummaryDto> Items);

/// <summary>IsInvitationPending: todavía no ha creado su contraseña.</summary>
public sealed record StaffMemberDto(
    Guid UserId,
    string Email,
    string FullName,
    AccountRole Role,
    bool IsActive,
    bool IsInvitationPending,
    bool IsTwoFactorEnabled,
    DateTime? LastLoginAt);

public interface IPeopleReadRepository
{
    Task<CustomerSummaryPageDto> GetCustomers(GetCustomersQuery filter, CancellationToken cancellationToken);

    Task<IReadOnlyList<StaffMemberDto>> GetStaffMembers(CancellationToken cancellationToken);
}

public sealed class GetCustomersQueryHandler(IPeopleReadRepository people) : QueryHandler<GetCustomersQuery, CustomerSummaryPageDto>
{
    public override Task<CustomerSummaryPageDto> Handle(GetCustomersQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return people.GetCustomers(query, cancellationToken);
    }
}

public sealed class GetStaffMembersQueryHandler(IPeopleReadRepository people) : QueryHandler<GetStaffMembersQuery, IReadOnlyList<StaffMemberDto>>
{
    public override Task<IReadOnlyList<StaffMemberDto>> Handle(GetStaffMembersQuery query, CancellationToken cancellationToken) =>
        people.GetStaffMembers(cancellationToken);
}
