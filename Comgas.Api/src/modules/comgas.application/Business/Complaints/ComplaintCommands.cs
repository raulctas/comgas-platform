using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Complaints;
using Comgas.Domain.Emails;
using Comgas.Domain.Orders;
using Comgas.Domain.PickupPoints;
using Microsoft.Extensions.Options;

namespace Comgas.Application.Business.Complaints;

/// <summary>Sección Complaints: el buzón del equipo que recibe cada consulta, queja o sugerencia. Vacío, no se avisa.</summary>
public sealed class ComplaintOptions
{
    public const string SectionName = "Complaints";

    public string? NotificationAddress { get; set; }
}

/// <summary>POST ~/complaints: consulta, queja o sugerencia, con o sin cuenta. Avisa por correo a quien la envía y al equipo.</summary>
public sealed record SubmitComplaintCommand : Command<TrackingCodeDto>
{
    [EnumDataType(typeof(ComplaintType))]
    public required ComplaintType Type { get; init; }

    /// <summary>Sin él, no es sobre un punto de entrega.</summary>
    public Guid? PickupPointId { get; init; }

    [RegularExpression("^[A-HJ-NP-Za-hj-np-z2-9]{10}$")]
    public string? ReservationCode { get; init; }

    [Required, StringLength(Complaint.MessageMaxLength, MinimumLength = 10)]
    public required string Message { get; init; }

    [Required, StringLength(Complaint.SenderNameMaxLength, MinimumLength = 2)]
    public required string SenderName { get; init; }

    [Required, EmailAddress, MaxLength(Complaint.SenderEmailMaxLength)]
    public required string SenderEmail { get; init; }

    [RegularExpression("^(es|en)$")]
    public string LanguageCode { get; init; } = EmailLanguage.Spanish;
}

public sealed record TrackingCodeDto(string TrackingCode);

public sealed class SubmitComplaintCommandHandler(
    IUnitOfWork unitOfWork,
    IComplaintRepository complaints,
    IPickupPointRepository pickupPoints,
    IOutboxEmailRepository outboxEmails,
    IOptions<ComplaintOptions> options) : CommandHandler<SubmitComplaintCommand, TrackingCodeDto>(unitOfWork)
{
    public override async Task<TrackingCodeDto> Handle(SubmitComplaintCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var point = command.PickupPointId is { } pointId ? await pickupPoints.GetById(pointId, cancellationToken) : null;
        _ = ReservationCode.TryParse(command.ReservationCode, out var code);
        var complaint = new Complaint(command.Type, point?.Id, code, command.Message, command.SenderName, command.SenderEmail, command.LanguageCode);
        complaints.Insert(complaint);

        // Sin el nombre ni el mensaje: cualquiera puede poner el correo de otra persona, y no debe servir para escribirle.
        outboxEmails.Insert(OutboxEmail.Queue(
            complaint.SenderEmail,
            EmailTemplateCode.ComplaintReceived,
            complaint.LanguageCode,
            JsonSerializer.Serialize(new Dictionary<string, string> { ["trackingCode"] = complaint.TrackingCode })));
        if (!string.IsNullOrWhiteSpace(options.Value.NotificationAddress))
        {
            outboxEmails.Insert(OutboxEmail.Queue(
                options.Value.NotificationAddress,
                EmailTemplateCode.StaffNewComplaint,
                EmailLanguage.Spanish,
                JsonSerializer.Serialize(new Dictionary<string, string>
                {
                    ["trackingCode"] = complaint.TrackingCode,
                    ["type"] = complaint.Type switch
                    {
                        ComplaintType.Complaint => "Queja",
                        ComplaintType.Suggestion => "Sugerencia",
                        _ => "Consulta",
                    },
                    ["senderName"] = complaint.SenderName,
                    ["senderEmail"] = complaint.SenderEmail,
                    ["pickupPointName"] = point?.Name ?? "Ninguno en concreto",
                    ["reservationCode"] = code?.Value ?? "No lo ha indicado",
                    ["message"] = complaint.Message,
                })));
        }

        await UnitOfWork.CommitAsync(cancellationToken);
        return new TrackingCodeDto(complaint.TrackingCode);
    }
}

/// <summary>PUT ~/management/complaints/{complaintId}/status: apunta que ya se respondió por correo, o la deja otra vez sin responder.</summary>
public sealed record SetComplaintStatusCommand : Command
{
    public Guid ComplaintId { get; init; }

    [AllowedValues(ComplaintStatus.Open, ComplaintStatus.Answered)]
    public required ComplaintStatus Status { get; init; }
}

public sealed class SetComplaintStatusCommandHandler(
    IUnitOfWork unitOfWork,
    IComplaintRepository complaints,
    IUserContextProvider currentUser,
    IDateTimeProvider clock) : CommandHandler<SetComplaintStatusCommand>(unitOfWork)
{
    public override async Task Handle(SetComplaintStatusCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var complaint = await complaints.GetById(command.ComplaintId, cancellationToken);
        if (command.Status == ComplaintStatus.Answered)
        {
            complaint.MarkAsAnswered(clock.UtcNow, currentUser.GetRequiredUserId());
        }
        else
        {
            complaint.Reopen();
        }

        await UnitOfWork.CommitAsync(cancellationToken);
    }
}
