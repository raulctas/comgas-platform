using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;

namespace Comgas.Domain.Cylinders;

/// <summary>
/// Cilindro de gas con su número de serie. Es del cliente que lo tiene (ContractId); en una recarga se cambia el vacío
/// por uno lleno, que pasa a ser suyo, y el vacío vuelve al almacén (ContractId null).
/// </summary>
public sealed class Cylinder : AggregateRoot
{
    public const int SerialNumberMaxLength = 30;
    public const int NominalWeightKilograms = 10;

    /// <summary>Para EF Core.</summary>
    private Cylinder()
    {
        SerialNumber = string.Empty;
    }

    private Cylinder(string serialNumber, decimal weightKilograms, decimal tareWeightKilograms)
    {
        SerialNumber = serialNumber;
        WeightKilograms = weightKilograms;
        TareWeightKilograms = tareWeightKilograms;
    }

    public string SerialNumber { get; private set; }

    /// <summary>Gas nominal (10 kg).</summary>
    public decimal WeightKilograms { get; private set; }

    /// <summary>Peso del cilindro vacío, grabado en él.</summary>
    public decimal TareWeightKilograms { get; private set; }

    public Guid? ContractId { get; private set; }

    public Guid? LastOrderId { get; private set; }

    /// <summary>Se registra la primera vez que pasa por un punto. Número único (base de datos); tara entre 5 y 30 kg.</summary>
    public static Cylinder Register(string serialNumber, decimal weightKilograms, decimal tareWeightKilograms)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serialNumber);
        if (weightKilograms != NominalWeightKilograms)
        {
            throw new ArgumentOutOfRangeException(nameof(weightKilograms), "Cylinders hold 10 kg of gas.");
        }

        if (tareWeightKilograms is < 5 or > 30)
        {
            throw new ArgumentOutOfRangeException(nameof(tareWeightKilograms), "The tare weight is between 5 and 30 kg.");
        }

        return new Cylinder(NormalizeSerialNumber(serialNumber), weightKilograms, tareWeightKilograms);
    }

    /// <summary>Como se guarda el número: en mayúsculas y sin espacios.</summary>
    public static string NormalizeSerialNumber(string serialNumber)
    {
        ArgumentNullException.ThrowIfNull(serialNumber);
        return string.Concat(serialNumber.Where(character => !char.IsWhiteSpace(character))).ToUpperInvariant();
    }

    /// <summary>Si, con ese peso en la báscula, tiene todo su gas. Pueden faltar 100 g, por la precisión de la báscula.</summary>
    public bool IsFull(decimal grossWeightKilograms) =>
        grossWeightKilograms - TareWeightKilograms >= WeightKilograms - 0.1m;

    /// <summary>Entregado lleno a un contrato en un pedido (sin pedido en los datos de ejemplo y las altas manuales).</summary>
    public void AssignTo(Guid contractId, Guid? orderId)
    {
        if (ContractId is { } holder && holder != contractId)
        {
            throw new ComgasException(ComgasErrors.CylinderHeldByAnotherContract, "The cylinder belongs to another contract.");
        }

        ContractId = contractId;
        LastOrderId = orderId;
    }

    /// <summary>El vacío que entrega el titular en una recarga vuelve al almacén.</summary>
    public void ReturnFrom(Guid contractId)
    {
        if (ContractId != contractId)
        {
            throw new ComgasException(ComgasErrors.CylinderHeldByAnotherContract, "The cylinder is not held by this contract.");
        }

        ContractId = null;
    }
}

public interface ICylinderRepository : IRepository<Cylinder>
{
    Task<int> CountHeldBy(Guid contractId, CancellationToken cancellationToken);

    /// <summary>Los que tiene un contrato, por número.</summary>
    Task<IReadOnlyList<Cylinder>> GetHeldBy(Guid contractId, CancellationToken cancellationToken);

    Task<Cylinder?> FindBySerialNumber(string serialNumber, CancellationToken cancellationToken);
}
