namespace Comgas.Domain.Emails;

/// <summary>Estado de un correo en la cola de envío.</summary>
public enum OutboxEmailStatus : byte
{
    Pending = 1,
    Sent = 2,
    Failed = 3,
}
