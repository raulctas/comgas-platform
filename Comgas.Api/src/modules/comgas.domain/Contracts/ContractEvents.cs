using Comgas.BuildingBlocks.Domain.Events;
using Comgas.BuildingBlocks.Domain.Persistence;

namespace Comgas.Domain.Contracts;

/// <summary>Contrato nuevo: se deja en cola contract.created al titular y commercial.contract_created a COMGAS SURL.</summary>
public sealed record CreatedContractDomainEvent(Guid ContractId, DateTime OccurredAt) : DomainEvent(OccurredAt);

public interface IContractRepository : IRepository<Contract>
{
    Task<Contract?> FindByNumber(ContractNumber number, CancellationToken cancellationToken);

    Task<Contract?> FindByIdempotencyKey(Guid idempotencyKey, CancellationToken cancellationToken);

    Task<IReadOnlyList<Contract>> GetByOwner(Guid userId, CancellationToken cancellationToken);
}

/// <summary>
/// Puerto de la secuencia de números de contrato: el siguiente correlativo del año, con bloqueo de fila en la misma
/// transacción que el alta (ContractNumberSequences).
/// </summary>
public interface IContractNumberSequence
{
    Task<int> Next(int year, CancellationToken cancellationToken);
}

/// <summary>Servicio de dominio: el número del siguiente contrato del año.</summary>
public sealed class ContractNumberGenerator(IContractNumberSequence sequence)
{
    public async Task<ContractNumber> Next(int year, CancellationToken cancellationToken) =>
        ContractNumber.Create(year, await sequence.Next(year, cancellationToken));
}

/// <summary>
/// Lo que puede comprar un contrato (IContractPurchaseRulesDomainService): cilindros nuevos hasta el límite de su segmento
/// menos los que ya tiene; recargas, tantas como cilindros tiene; módulos, siempre. Como mucho 10 de cada línea.
/// </summary>
public static class ContractPurchaseRules
{
    public const int MaxItemsPerLine = 10;

    public static int CylinderLimit(CustomerSegment segment) => segment == CustomerSegment.Business ? 10 : 2;

    public static int MaxItems(Contract contract, Products.ProductType type, int heldCylinders)
    {
        ArgumentNullException.ThrowIfNull(contract);
        if (!contract.CanBuy)
        {
            return 0;
        }

        var max = type switch
        {
            Products.ProductType.NewCylinderWithGas => CylinderLimit(contract.Segment) - heldCylinders,
            Products.ProductType.Refill => heldCylinders,
            _ => MaxItemsPerLine,
        };
        return Math.Clamp(max, 0, MaxItemsPerLine);
    }
}
