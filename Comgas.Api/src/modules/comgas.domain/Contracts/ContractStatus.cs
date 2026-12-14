namespace Comgas.Domain.Contracts;

/// <summary>Estado del contrato.</summary>
public enum ContractStatus : byte
{
    Active = 1,
    Suspended = 2,
    Terminated = 3,
}
