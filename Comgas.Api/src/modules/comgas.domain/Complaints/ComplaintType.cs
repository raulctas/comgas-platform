namespace Comgas.Domain.Complaints;

/// <summary>Tipo de mensaje: desde Contacto, una consulta; desde «Quejas y sugerencias», lo demás.</summary>
public enum ComplaintType : byte
{
    Contact = 1,
    Complaint = 2,
    Suggestion = 3,
}
