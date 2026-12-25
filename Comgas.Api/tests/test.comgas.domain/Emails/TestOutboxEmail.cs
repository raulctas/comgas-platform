using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain.Emails;

namespace Comgas.Domain.Tests.Emails;

[TestClass]
public sealed class TestOutboxEmail
{
    private static readonly DateTime Now = new(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void QueueCreatesAPendingEmail()
    {
        var email = OutboxEmail.Queue(" ana@example.com ", EmailTemplateCode.OrderPaid, "EN", """{"a":"1"}""", "0123456789abcdef0123456789abcdef", "invoice");

        Assert.AreEqual("ana@example.com", email.RecipientEmail);
        Assert.AreEqual(EmailTemplateCode.OrderPaid, email.TemplateCode);
        Assert.AreEqual(EmailLanguage.English, email.LanguageCode);
        Assert.AreEqual("""{"a":"1"}""", email.TemplateData);
        Assert.AreEqual("0123456789abcdef0123456789abcdef", email.CorrelationId);
        Assert.AreEqual("invoice", email.AttachmentKind);
        Assert.AreEqual(OutboxEmailStatus.Pending, email.Status);
        Assert.AreEqual(0, email.AttemptsQuantity);
        Assert.IsNull(email.NextAttemptAt);
        Assert.IsNull(email.SentAt);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("fr")]
    public void QueueUsesSpanishForOtherLanguages(string? language)
    {
        var email = OutboxEmail.Queue("ana@example.com", EmailTemplateCode.CommercialContractCreated, language, "{}");

        Assert.AreEqual(EmailLanguage.Spanish, email.LanguageCode);
        Assert.IsNull(email.CorrelationId);
        Assert.IsNull(email.AttachmentKind);
    }

    [TestMethod]
    public void QueueRejectsUnknownTemplatesAndEmptyValues()
    {
        Assert.ThrowsException<ArgumentException>(() => OutboxEmail.Queue("ana@example.com", "order.unknown", "es", "{}"));
        Assert.ThrowsException<ArgumentException>(() => OutboxEmail.Queue(" ", EmailTemplateCode.OrderPaid, "es", "{}"));
        Assert.ThrowsException<ArgumentException>(() => OutboxEmail.Queue("ana@example.com", EmailTemplateCode.OrderPaid, "es", " "));
    }

    [TestMethod]
    public void MarkAsSentClearsTheRetry()
    {
        var email = Pending();
        email.RegisterFailedAttempt("timeout", Now);

        email.MarkAsSent(Now.AddMinutes(2));

        Assert.AreEqual(OutboxEmailStatus.Sent, email.Status);
        Assert.AreEqual(Now.AddMinutes(2), email.SentAt);
        Assert.IsNull(email.NextAttemptAt);
        Assert.IsNull(email.LastError);
        Assert.AreEqual(1, email.AttemptsQuantity);
    }

    [TestMethod]
    public void RegisterFailedAttemptWaitsLongerEachTimeAndFailsOnTheFifth()
    {
        var email = Pending();
        var waits = new List<TimeSpan>();

        for (var attempt = 1; attempt < OutboxEmail.MaxAttempts; attempt++)
        {
            email.RegisterFailedAttempt($"error {attempt}", Now);
            waits.Add(email.NextAttemptAt!.Value - Now);
            Assert.AreEqual(OutboxEmailStatus.Pending, email.Status);
        }

        email.RegisterFailedAttempt("error 5", Now);

        CollectionAssert.AreEqual(new[] { TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15), TimeSpan.FromMinutes(60) }, waits);
        Assert.AreEqual(OutboxEmailStatus.Failed, email.Status);
        Assert.AreEqual(5, email.AttemptsQuantity);
        Assert.AreEqual("error 5", email.LastError);
        Assert.IsNull(email.NextAttemptAt);
    }

    [TestMethod]
    public void RegisterFailedAttemptCutsLongErrors()
    {
        var email = Pending();

        email.RegisterFailedAttempt(new string('x', OutboxEmail.LastErrorMaxLength + 10), Now);

        Assert.AreEqual(OutboxEmail.LastErrorMaxLength, email.LastError!.Length);
        Assert.ThrowsException<ArgumentNullException>(() => email.RegisterFailedAttempt(null!, Now));
    }

    [TestMethod]
    public void RetryPutsAFailedEmailBackInTheQueue()
    {
        var email = Pending();
        for (var attempt = 0; attempt < OutboxEmail.MaxAttempts; attempt++)
        {
            email.RegisterFailedAttempt("smtp down", Now);
        }

        email.Retry();

        Assert.AreEqual(OutboxEmailStatus.Pending, email.Status);
        Assert.AreEqual(0, email.AttemptsQuantity);
        Assert.IsNull(email.LastError);
        Assert.IsNull(email.NextAttemptAt);
    }

    [TestMethod]
    public void RetryThrowsWhenTheEmailHasNotFailed()
    {
        var exception = Assert.ThrowsException<ComgasException>(() => Pending().Retry());

        Assert.AreEqual(ComgasErrors.EmailNotFailed, exception.ErrorType);
    }

    [TestMethod]
    public void EveryTemplateCodeIsListedOnce()
    {
        Assert.AreEqual(23, EmailTemplateCode.All.Count);
        Assert.AreEqual(23, EmailTemplateCode.All.Distinct().Count());
        CollectionAssert.AreEqual(new[] { "es", "en" }, EmailLanguage.All.ToArray());
    }

    private static OutboxEmail Pending() => OutboxEmail.Queue("ana@example.com", EmailTemplateCode.OrderPaid, "es", "{}");
}
