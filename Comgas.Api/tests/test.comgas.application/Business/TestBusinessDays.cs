using System.Globalization;
using Comgas.Application.Business;

namespace Test.Comgas.Application.Business;

[TestClass]
public sealed class TestBusinessDays
{
    [TestMethod]
    [DataRow(null, null, true)]
    [DataRow("2027-01-13", "2027-01-13", true)]
    [DataRow("2027-01-13", null, true)]
    [DataRow(null, "2027-01-13", true)]
    [DataRow("2027-01-14", "2027-01-13", false)]
    [DataRow("0001-01-01", "2027-01-13", false)]
    [DataRow("2027-01-13", "9999-12-31", false)]
    public void TheFirstDayIsNotAfterTheLastOneAndBothAreInThisCentury(string? from, string? to, bool isValid) =>
        Assert.AreEqual(isValid, !BusinessDays.Validate(Day(from), Day(to)).Any());

    private static DateOnly? Day(string? text) => text is null ? null : DateOnly.Parse(text, CultureInfo.InvariantCulture);
}
