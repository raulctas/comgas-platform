using Comgas.BuildingBlocks.Domain.Entities;

namespace Comgas.Domain.Contracts;

/// <summary>
/// Una corrección de datos o un cambio de estado hecho desde el panel; quién y cuándo, en CreatedBy y CreatedAt. Guarda
/// qué datos cambiaron, no los valores: son personales. Nunca se modifica.
/// </summary>
public sealed class ContractChange : Entity
{
    public const int NoteMaxLength = 500;
    public const int ChangedFieldsMaxLength = 200;

    /// <summary>Para EF Core.</summary>
    private ContractChange() => Note = string.Empty;

    internal ContractChange(Guid contractId, string note, ContractStatus? statusTo, string? changedFields)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(note);
        ContractId = contractId;
        Note = note.Trim();
        StatusTo = statusTo;
        ChangedFields = changedFields;
    }

    public Guid ContractId { get; private set; }

    /// <summary>null si fue una corrección de datos.</summary>
    public ContractStatus? StatusTo { get; private set; }

    /// <summary>Nombres de los datos corregidos, separados por comas; null si fue un cambio de estado.</summary>
    public string? ChangedFields { get; private set; }

    public string Note { get; private set; }

    protected override bool CanBeDeleted => false;
}
