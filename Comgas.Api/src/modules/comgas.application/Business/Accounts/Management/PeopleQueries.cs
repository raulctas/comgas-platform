using System.ComponentModel.DataAnnotations;
using Comgas.Application.Business.Orders.Management;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.Domain.Contracts;
using Comgas.Domain.Users;

namespace Comgas.Application.Business.Accounts.Management;

/// <summary>
/// GET ~/management/customers: los clientes por nombre. Un cliente es una cuenta con sus contratos, o el titular de un
/// contrato que no está en ninguna cuenta. Un gestor solo ve a los que tienen algún pedido en sus puntos.
/// </summary>
public sealed record GetCustomersQuery : Query<CustomerSummaryPageDto>
{
    /// <summary>Nombre, correo, teléfono o número de contrato completo.</summary>
    [StringLength(60)]
    public string? Search { get; init; }

    /// <summary>Sin él, todos.</summary>
    [EnumDataType(typeof(CustomerStatus))]
    public CustomerStatus? Status { get; init; }

    /// <summary>Solo los que tienen algún pedido en este punto, y solo cuenta esos pedidos.</summary>
    public Guid? PickupPointId { get; init; }

    [Range(0, int.MaxValue)]
    public int PageIndex { get; init; }

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;
}

/// <summary>Cómo está el acceso de un cliente. Cada uno tiene solo un estado.</summary>
public enum CustomerStatus
{
    /// <summary>Puede entrar y tiene el correo confirmado.</summary>
    Active,

    /// <summary>Se registró, pero no ha confirmado el correo.</summary>
    Unconfirmed,

    /// <summary>Lo dio de alta un administrador y todavía no ha creado su contraseña.</summary>
    Invited,

    /// <summary>Un administrador le ha quitado el acceso.</summary>
    Blocked,

    /// <summary>Titular de un contrato que no está en ninguna cuenta.</summary>
    WithoutAccount,
}

/// <summary>GET ~/management/staff-members: gestores y administradores, por nombre.</summary>
public sealed record GetStaffMembersQuery : Query<IReadOnlyList<StaffMemberDto>>;

public sealed record CustomerContractDto(string ContractNumber, ContractStatus Status, string? MunicipalityName, int OrdersQuantity, int OpenOrdersQuantity);

/// <summary>CustomerId es el de la cuenta o, sin cuenta (WithoutAccount), el del contrato.</summary>
public sealed record CustomerSummaryDto(
    Guid CustomerId,
    CustomerStatus Status,
    string FullName,
    string Email,
    string? Phone,
    string? CountryId,
    string LanguageCode,
    IReadOnlyList<CustomerContractDto> Contracts);

public sealed record CustomerSummaryPageDto(int PageIndex, int TotalCount, int TotalPages, IReadOnlyList<CustomerSummaryDto> Items);

/// <summary>IsInvitationPending: todavía no ha creado su contraseña. PickupPoints: los de un gestor; sin ninguno no ve pedidos.</summary>
public sealed record StaffMemberDto(
    Guid UserId,
    string Email,
    string FullName,
    AccountRole Role,
    bool IsActive,
    bool IsInvitationPending,
    bool IsTwoFactorEnabled,
    DateTime? LastLoginAt,
    IReadOnlyList<OrderPickupPointDto> PickupPoints);

/// <summary>Los pedidos de un contrato. Pending: los abiertos y los cancelados con dinero por devolver.</summary>
public sealed record ContractOrdersCount(int Total, int Pending);

public interface IPeopleReadRepository
{
    /// <summary>Con pickupPointLimit, solo los que tienen algún pedido en esos puntos, y solo cuenta esos pedidos.</summary>
    Task<CustomerSummaryPageDto> GetCustomers(GetCustomersQuery filter, IReadOnlyCollection<Guid>? pickupPointLimit, CancellationToken cancellationToken);

    Task<IReadOnlyList<StaffMemberDto>> GetStaffMembers(CancellationToken cancellationToken);

    Task<ContractOrdersCount> CountOrders(Guid contractId, CancellationToken cancellationToken);
}

public sealed class GetCustomersQueryHandler(IPeopleReadRepository people, ManagedOrderAccess access) : QueryHandler<GetCustomersQuery, CustomerSummaryPageDto>
{
    public override async Task<CustomerSummaryPageDto> Handle(GetCustomersQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var limit = await access.GetPickupPointLimit(cancellationToken);
        if (query.PickupPointId is { } pickupPointId)
        {
            // El filtro no se salta el límite del gestor.
            limit = limit is null || limit.Contains(pickupPointId) ? [pickupPointId] : [];
        }

        return await people.GetCustomers(query, limit, cancellationToken);
    }
}

public sealed class GetStaffMembersQueryHandler(IPeopleReadRepository people) : QueryHandler<GetStaffMembersQuery, IReadOnlyList<StaffMemberDto>>
{
    public override Task<IReadOnlyList<StaffMemberDto>> Handle(GetStaffMembersQuery query, CancellationToken cancellationToken) =>
        people.GetStaffMembers(cancellationToken);
}
