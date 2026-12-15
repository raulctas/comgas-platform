using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain.Common;
using Comgas.Domain.Locations;
using Comgas.Domain.Orders;
using Comgas.Domain.Payments;
using Comgas.Domain.PickupPoints;

namespace Comgas.Domain.Tests.Payments;

[TestClass]
public sealed class TestPayment
{
    private static readonly DateTime Now = new(2027, 3, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly TimeZoneInfo Havana = TimeZoneInfo.FindSystemTimeZoneById("America/Havana");

    [TestMethod]
    public void SucceedChecksTheAmountAndIgnoresRepeatedNotifications()
    {
        var payment = Payment.Start(Guid.CreateVersion7(), Money.Dollars(144), PaymentProvider.Fake);

        var mismatch = Assert.ThrowsException<ComgasException>(() => payment.Succeed("R1", Money.Dollars(143), "{}", Now));
        var first = payment.Succeed("R1", Money.Dollars(144), "{}", Now);
        var repeated = payment.Succeed("R1", Money.Dollars(144), "{}", Now);
        var other = Assert.ThrowsException<ConflictException>(() => payment.Succeed("R2", Money.Dollars(144), "{}", Now));

        Assert.AreEqual(ComgasErrors.PaymentAmountMismatch, mismatch.ErrorType);
        Assert.IsTrue(first);
        Assert.IsFalse(repeated);
        Assert.AreEqual(ComgasErrors.PaymentAlreadyCompleted, other.ErrorType);
        Assert.AreEqual(PaymentStatus.Succeeded, payment.Status);
        Assert.AreEqual("R1", payment.ProviderReference);
        Assert.AreEqual(Now, payment.CompletedAt);
        Assert.ThrowsException<ConflictException>(() => payment.Fail("R1", "{}", Now));
    }

    [TestMethod]
    public void FailHappensOnce()
    {
        var payment = Payment.Start(Guid.CreateVersion7(), Money.Dollars(39), PaymentProvider.Fake);

        Assert.IsTrue(payment.Fail(null, "{}", Now));
        Assert.IsFalse(payment.Fail(null, "{}", Now));
        Assert.AreEqual(PaymentStatus.Failed, payment.Status);
        Assert.ThrowsException<ConflictException>(() => payment.Succeed("R1", Money.Dollars(39), "{}", Now));
    }

    [TestMethod]
    public void PickupCodesFollowTheQrFormat()
    {
        var reservation = ReservationCode.Generate();

        var code = PickupCode.Generate(reservation);

        StringAssert.StartsWith(code.Content, $"CG1.{reservation.Value}.");
        Assert.AreEqual(6, code.VerificationCode.Length);
        Assert.AreEqual(22, code.Content.Split('.')[2].Length);
    }

    [TestMethod]
    [DataRow("2027-03-01T12:00:00Z", "2027-03-02T13:00:00Z", DisplayName = "Martes abierto: pago + 24 h")]
    [DataRow("2027-03-02T23:00:00Z", "2027-03-09T13:00:00Z", DisplayName = "Miércoles cerrado: el martes siguiente al abrir")]
    [DataRow("2027-03-01T10:00:00Z", "2027-03-02T13:00:00Z", DisplayName = "Antes de abrir: a la apertura")]
    public void PickupStartsAtTheNextOpening(string paidAt, string expected)
    {
        // Martes de 08:00 a 16:00 en Cuba (UTC-5 en marzo antes del horario de verano).
        var hours = Point().OpeningHours;

        var (availableFrom, followUpAt) = PickupWindowCalculator.Calculate(DateTime.Parse(paidAt, null, System.Globalization.DateTimeStyles.AdjustToUniversal), hours, Havana);

        Assert.AreEqual(DateTime.Parse(expected, null, System.Globalization.DateTimeStyles.AdjustToUniversal), availableFrom);
        Assert.AreEqual(availableFrom.AddHours(72), followUpAt);
    }

    private static PickupPoint Point()
    {
        var municipality = new Municipality(Guid.CreateVersion7(), Guid.CreateVersion7(), "Cruces");
        municipality.Activate();
        return PickupPoint.Create("CFG-CRU", municipality, new PickupPointData("COMGAS Cruces", "Calle 1", null, null, [new OpeningHours(WeekDay.Tuesday, new TimeOnly(8, 0), new TimeOnly(16, 0))], [], 1, true));
    }
}
