using Comgas.Domain.Orders;
using Comgas.Domain.PickupPoints;

namespace Comgas.Domain.Tests.Orders;

[TestClass]
public sealed class TestPickup
{
    private static readonly OpeningHours[] TuesdayAndSunday =
    [
        new(WeekDay.Tuesday, new TimeOnly(8, 0), new TimeOnly(16, 0)),
        new(WeekDay.Sunday, new TimeOnly(9, 0), new TimeOnly(12, 0)),
    ];

    [TestMethod]
    // El 12 de enero de 2027 es martes.
    [DataRow("2027-01-12T10:30", "2027-01-12T10:30", DisplayName = "Abierto")]
    [DataRow("2027-01-12T06:00", "2027-01-12T08:00", DisplayName = "Todavía no ha abierto")]
    [DataRow("2027-01-12T16:00", "2027-01-17T09:00", DisplayName = "Ya ha cerrado: el domingo")]
    [DataRow("2027-01-17T12:30", "2027-01-19T08:00", DisplayName = "Cambio de semana")]
    public void ThePickupStartsWhenThePointIsOpen(string from, string expected)
    {
        var local = Date(from);

        Assert.AreEqual(Date(expected), local + PickupWindow.UntilOpen(local, TuesdayAndSunday));
    }

    [TestMethod]
    public void APointThatOnlyOpensOneDayWaitsAWeekAndOneWithoutHoursDoesNotWait()
    {
        var local = Date("2027-01-12T17:00");

        Assert.AreEqual(Date("2027-01-19T08:00"), local + PickupWindow.UntilOpen(local, TuesdayAndSunday[..1]));
        Assert.AreEqual(TimeSpan.Zero, PickupWindow.UntilOpen(local, []));
        Assert.ThrowsException<ArgumentNullException>(() => PickupWindow.UntilOpen(local, null!));
    }

    [TestMethod]
    public void ThePickupCodeIsRandomNamesItsOrderAndIsReadBack()
    {
        var reservationCode = ReservationCode.Generate();
        var code = PickupCode.Generate(reservationCode);

        StringAssert.Matches(code.Content, new($"^CG1\\.{reservationCode.Value}\\.[A-Za-z0-9_-]{{22}}$"));
        Assert.AreEqual(PickupCode.VerificationCodeLength, code.VerificationCode.Length);
        Assert.AreEqual(code, PickupCode.Parse(code.ToString()));
        Assert.AreNotEqual(code, PickupCode.Generate(reservationCode));
        Assert.ThrowsException<FormatException>(() => PickupCode.Parse("nada"));
        Assert.ThrowsException<ArgumentNullException>(() => PickupCode.Parse(null!));
        Assert.ThrowsException<ArgumentNullException>(() => PickupCode.Generate(null!));
    }

    private static DateTime Date(string text) => DateTime.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
}
