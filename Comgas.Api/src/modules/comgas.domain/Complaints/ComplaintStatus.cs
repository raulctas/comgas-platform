namespace Comgas.Domain.Complaints;

/// <summary>Estado de una queja o mensaje.</summary>
public enum ComplaintStatus : byte
{
    Open = 1,
    Answered = 2,
    Closed = 3,
}
