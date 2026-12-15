using AutoFixture;
using Comgas.Application.Business.Emails;
using Comgas.Application.Business.Emails.Commands.SendPendingOutboxEmails;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain.Emails;
using Moq;

namespace Comgas.Application.Tests.Business.Emails;

[TestClass]
public sealed class TestSendPendingOutboxEmailsCommandHandler : CommandHandlerTesterBase<SendPendingOutboxEmailsCommandHandler>
{
    private static readonly RenderedEmail Rendered = new("Subject", "<p>Html</p>", "Text");

    private readonly Mock<IEmailAttachmentProvider> _invoices = new();

    public TestSendPendingOutboxEmailsCommandHandler()
    {
        GetMock<IEmailSender>();
        GetMock<IOutboxEmailRepository>();
        _invoices.SetupGet(provider => provider.Kind).Returns("invoice");
        Fixture.Inject<IEnumerable<IEmailAttachmentProvider>>([_invoices.Object]);
        GetMock<IEmailRenderer>().Setup(renderer => renderer.Render(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).Returns(Rendered);
    }

    [TestMethod]
    public async Task HandleSendsPendingEmails()
    {
        var email = Queue();
        ReadyToSend(25, email);

        var result = await Sut.Handle(new SendPendingOutboxEmailsCommand { BatchSize = 25 }, CancellationToken);

        Assert.AreEqual(new SendPendingOutboxEmailsResult(1, 1, 0, 0), result);
        Assert.AreEqual(OutboxEmailStatus.Sent, email.Status);
        Assert.AreEqual(Now, email.SentAt);
        GetMock<IEmailRenderer>().Verify(renderer => renderer.Render(EmailTemplateCode.OrderPaid, "en", """{"payerName":"Ana"}"""));
        GetMock<IEmailSender>().Verify(sender => sender.SendAsync(
            It.Is<EmailMessage>(message => message.To == "ana@example.com" && message.Subject == "Subject" && message.HtmlBody == "<p>Html</p>" &&
                message.TextBody == "Text" && message.Attachments.Count == 0),
            CancellationToken));
        VerifyCommitted();
    }

    [TestMethod]
    public async Task HandleAttachesInvoicePdf()
    {
        var email = Queue("invoice");
        var pdf = new EmailAttachment("factura.pdf", "application/pdf", new byte[] { 1, 2, 3 });
        _invoices.Setup(provider => provider.GetAttachments(email, CancellationToken)).ReturnsAsync([pdf]);
        ReadyToSend(50, email);

        await Sut.Handle(new SendPendingOutboxEmailsCommand(), CancellationToken);

        GetMock<IEmailSender>().Verify(sender => sender.SendAsync(It.Is<EmailMessage>(message => message.Attachments.Single() == pdf), CancellationToken));
        Assert.AreEqual(OutboxEmailStatus.Sent, email.Status);
    }

    [TestMethod]
    public async Task HandleRegistersFailedAttemptWhenSenderFails()
    {
        var failing = Queue();
        var working = Queue();
        ReadyToSend(50, failing, working);
        var calls = 0;
        GetMock<IEmailSender>()
            .Setup(sender => sender.SendAsync(It.IsAny<EmailMessage>(), CancellationToken))
            .Returns(() => ++calls == 1 ? Task.FromException(new InvalidOperationException("SMTP down")) : Task.CompletedTask);

        var result = await Sut.Handle(new SendPendingOutboxEmailsCommand(), CancellationToken);

        Assert.AreEqual(new SendPendingOutboxEmailsResult(2, 1, 1, 0), result);
        Assert.AreEqual(OutboxEmailStatus.Pending, failing.Status);
        Assert.AreEqual("InvalidOperationException: SMTP down", failing.LastError);
        Assert.AreEqual(Now.AddMinutes(1), failing.NextAttemptAt);
        Assert.AreEqual(OutboxEmailStatus.Sent, working.Status);
        VerifyCommitted(Times.Exactly(2));
    }

    [TestMethod]
    public async Task HandleFailsTheEmailOnTheLastAttempt()
    {
        var email = Queue();
        for (var attempt = 1; attempt < OutboxEmail.MaxAttempts; attempt++)
        {
            email.RegisterFailedAttempt("SMTP down", Now);
        }

        ReadyToSend(50, email);
        GetMock<IEmailRenderer>().Setup(renderer => renderer.Render(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Throws(new InvalidOperationException("The email data has no 'payerName'."));

        var result = await Sut.Handle(new SendPendingOutboxEmailsCommand(), CancellationToken);

        Assert.AreEqual(new SendPendingOutboxEmailsResult(1, 0, 0, 1), result);
        Assert.AreEqual(OutboxEmailStatus.Failed, email.Status);
        GetMock<IEmailSender>().Verify(sender => sender.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [TestMethod]
    public async Task HandleCountsAMissingAttachmentProviderAsAFailedAttempt()
    {
        var email = Queue("conciliation");
        ReadyToSend(50, email);

        await Sut.Handle(new SendPendingOutboxEmailsCommand(), CancellationToken);

        Assert.AreEqual("InvalidOperationException: No attachment provider for 'conciliation'.", email.LastError);
        GetMock<IEmailSender>().Verify(sender => sender.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [TestMethod]
    public async Task HandleStopsWhenCancelled()
    {
        var email = Queue();
        ReadyToSend(50, email);
        GetMock<IEmailSender>().Setup(sender => sender.SendAsync(It.IsAny<EmailMessage>(), CancellationToken)).ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsExceptionAsync<OperationCanceledException>(() => Sut.Handle(new SendPendingOutboxEmailsCommand(), CancellationToken));

        Assert.AreEqual(0, email.AttemptsQuantity);
        VerifyNotCommitted();
    }

    [TestMethod]
    public async Task HandleThrowsWithoutCommand()
    {
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }

    private static OutboxEmail Queue(string? attachmentKind = null) =>
        OutboxEmail.Queue("ana@example.com", EmailTemplateCode.OrderPaid, "en", """{"payerName":"Ana"}""", attachmentKind: attachmentKind);

    private void ReadyToSend(int batchSize, params OutboxEmail[] emails) =>
        GetMock<IOutboxEmailRepository>().Setup(repository => repository.GetReadyToSend(Now, batchSize, CancellationToken)).ReturnsAsync(emails);
}
