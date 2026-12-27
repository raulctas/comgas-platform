using Comgas.Application.Business.Complaints;
using Comgas.Application.Business.Sales;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain.Complaints;
using Comgas.Domain.Emails;
using Comgas.Domain.PickupPoints;
using Microsoft.Extensions.Options;
using Moq;

namespace Test.Comgas.Application.Business.Complaints;

[TestClass]
public sealed class TestComplaints
{
    private static readonly Guid Cruces = Guid.NewGuid();

    [TestMethod]
    [DataRow(null, 1)]
    [DataRow(" ", 1)]
    [DataRow("equipo@example.com", 2)]
    public async Task TheTeamIsOnlyNotifiedIfItHasAMailbox(string? address, int emails)
    {
        var outbox = new Mock<IOutboxEmailRepository>();
        var handler = new SubmitComplaintCommandHandler(
            Mock.Of<IUnitOfWork>(),
            Mock.Of<IComplaintRepository>(),
            Mock.Of<IPickupPointRepository>(),
            outbox.Object,
            Options.Create(new ComplaintOptions { NotificationAddress = address }));

        await handler.Handle(
            new SubmitComplaintCommand { Type = ComplaintType.Suggestion, Message = "Abrid los domingos.", SenderName = "Ana", SenderEmail = "ana@example.com" },
            CancellationToken.None);

        outbox.Verify(item => item.Insert(It.IsAny<OutboxEmail>()), Times.Exactly(emails));
    }

    /// <summary>Miércoles 13 de enero de 2027, 10:00 en Cuba (UTC-5): la semana empieza el lunes 11 a las 5:00 UTC.</summary>
    [TestMethod]
    public async Task StatisticsCountEachPointSinceTheStartOfThePeriodInCuba()
    {
        var clock = new Mock<IDateTimeProvider>();
        clock.SetupGet(item => item.UtcNow).Returns(new DateTime(2027, 1, 13, 15, 0, 0, DateTimeKind.Utc));
        clock.Setup(item => item.ToBusinessTime(It.IsAny<DateTime>())).Returns((DateTime utc) => utc.AddHours(-5));
        var monday = new DateTime(2027, 1, 11, 5, 0, 0, DateTimeKind.Utc);
        var complaints = new Mock<IComplaintReadRepository>();
        complaints.Setup(item => item.GetSince(It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(
        [
            new ComplaintSummary(monday.AddHours(-1), ComplaintType.Complaint, ComplaintStatus.Open, Cruces, "Cruces"),
            new ComplaintSummary(monday, ComplaintType.Suggestion, ComplaintStatus.Open, null, null),
            new ComplaintSummary(monday, ComplaintType.Complaint, ComplaintStatus.Answered, Cruces, "Cruces"),
            new ComplaintSummary(monday, ComplaintType.Complaint, ComplaintStatus.Open, Cruces, "Cruces"),
            new ComplaintSummary(monday, ComplaintType.Suggestion, ComplaintStatus.Answered, Cruces, "Cruces"),
        ]);

        var points = await new GetComplaintStatisticsQueryHandler(complaints.Object, clock.Object)
            .Handle(new GetComplaintStatisticsQuery { Unit = SalesPeriodUnit.Week, Periods = 1 }, CancellationToken.None);

        CollectionAssert.AreEqual(
            new[] { new PickupPointComplaintsDto(Cruces, "Cruces", 2, 1, 1), new PickupPointComplaintsDto(null, null, 0, 1, 1) },
            points.ToArray());
    }
}
