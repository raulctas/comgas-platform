using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain.Complaints;
using Comgas.Domain.Orders;

namespace Comgas.Domain.Tests.Complaints;

[TestClass]
public sealed class TestComplaint
{
    [TestMethod]
    public void ItStartsOpenWithItsOwnTrackingCode()
    {
        var code = ReservationCode.Generate();
        var point = Guid.NewGuid();
        var complaint = new Complaint(ComplaintType.Complaint, point, code, " El cilindro venía sin tapón. ", " Ana ", " ana@example.com ", "fr");

        Assert.AreEqual(Complaint.TrackingCodeLength, complaint.TrackingCode.Length);
        Assert.AreEqual((ComplaintType.Complaint, ComplaintStatus.Open, point, code), (complaint.Type, complaint.Status, complaint.PickupPointId!.Value, complaint.ReservationCode!));
        Assert.AreEqual(("El cilindro venía sin tapón.", "Ana", "ana@example.com", "es"), (complaint.Message, complaint.SenderName, complaint.SenderEmail, complaint.LanguageCode));
        Assert.ThrowsException<ComgasException>(complaint.Delete);
    }

    [TestMethod]
    public void AnsweringItTwiceKeepsWhoDidItFirstAndItCanBeReopened()
    {
        var complaint = new Complaint(ComplaintType.Suggestion, null, null, "Abrid los domingos.", "Ana", "ana@example.com", "en");
        var (first, now) = (Guid.NewGuid(), new DateTime(2027, 1, 13, 15, 0, 0, DateTimeKind.Utc));

        complaint.MarkAsAnswered(now, first);
        complaint.MarkAsAnswered(now.AddDays(1), Guid.NewGuid());
        Assert.AreEqual((ComplaintStatus.Answered, now, first), (complaint.Status, complaint.AnsweredAt!.Value, complaint.AnsweredBy!.Value));

        complaint.Reopen();
        Assert.AreEqual((ComplaintStatus.Open, (DateTime?)null, (Guid?)null), (complaint.Status, complaint.AnsweredAt, complaint.AnsweredBy));
    }
}
