namespace Comgas.Domain.Complaints;

/// <summary>Tipo de mensaje del formulario de contacto.</summary>
public enum ComplaintType : byte
{
    Contact = 1,
    Complaint = 2,
    Suggestion = 3,
}
