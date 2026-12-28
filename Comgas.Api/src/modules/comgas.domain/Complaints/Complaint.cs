using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain.Emails;
using Comgas.Domain.Orders;

namespace Comgas.Domain.Complaints;

/// <summary>
/// Consulta, queja o sugerencia enviada desde la web, sin necesidad de cuenta. Se responde por correo; aquí solo se apunta que ya se
/// respondió, quién y cuándo.
/// </summary>
public sealed class Complaint : AggregateRoot
{
    public const int TrackingCodeLength = 8;
    public const int MessageMaxLength = 4000;
    public const int SenderNameMaxLength = 120;
    public const int SenderEmailMaxLength = 254;

    /// <summary>Para EF Core.</summary>
    private Complaint()
    {
        TrackingCode = Message = SenderName = SenderEmail = LanguageCode = string.Empty;
    }

    public Complaint(ComplaintType type, Guid? pickupPointId, ReservationCode? reservationCode, string message, string senderName, string senderEmail, string? languageCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        ArgumentException.ThrowIfNullOrWhiteSpace(senderName);
        ArgumentException.ThrowIfNullOrWhiteSpace(senderEmail);
        TrackingCode = ReservationCode.RandomString(TrackingCodeLength);
        Type = type;
        Status = ComplaintStatus.Open;
        PickupPointId = pickupPointId;
        ReservationCode = reservationCode;
        Message = message.Trim();
        SenderName = senderName.Trim();
        SenderEmail = senderEmail.Trim();
        LanguageCode = EmailLanguage.Normalize(languageCode);
    }

    /// <summary>El número que se le da a quien la envía.</summary>
    public string TrackingCode { get; private set; }

    public ComplaintType Type { get; private set; }

    public ComplaintStatus Status { get; private set; }

    /// <summary>null si no es sobre un punto de entrega.</summary>
    public Guid? PickupPointId { get; private set; }

    /// <summary>El que escribió quien la envía: puede no ser suyo o no existir.</summary>
    public ReservationCode? ReservationCode { get; private set; }

    public string Message { get; private set; }

    public string SenderName { get; private set; }

    public string SenderEmail { get; private set; }

    public string LanguageCode { get; private set; }

    public DateTime? AnsweredAt { get; private set; }

    public Guid? AnsweredBy { get; private set; }

    protected override bool CanBeDeleted => false;

    /// <summary>Repetirlo no cambia quién ni cuándo.</summary>
    public void MarkAsAnswered(DateTime answeredAt, Guid answeredBy)
    {
        if (Status == ComplaintStatus.Answered)
        {
            return;
        }

        Status = ComplaintStatus.Answered;
        AnsweredAt = answeredAt;
        AnsweredBy = answeredBy;
    }

    /// <summary>Vuelve a estar sin responder, si se marcó por error.</summary>
    public void Reopen()
    {
        Status = ComplaintStatus.Open;
        AnsweredAt = null;
        AnsweredBy = null;
    }
}

public interface IComplaintRepository : IRepository<Complaint>;
