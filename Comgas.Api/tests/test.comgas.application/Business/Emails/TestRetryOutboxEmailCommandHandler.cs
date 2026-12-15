using Comgas.Application.Business.Emails.Commands.RetryOutboxEmail;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain.Emails;
using Moq;

namespace Comgas.Application.Tests.Business.Emails;

[TestClass]
public sealed class TestRetryOutboxEmailCommandHandler : CommandHandlerTesterBase<RetryOutboxEmailCommandHandler>
{
    [TestMethod]
    public async Task HandlePutsTheEmailBackInTheQueue()
    {
        var email = OutboxEmail.Queue("ana@example.com", EmailTemplateCode.OrderPaid, "es", "{}");
        for (var attempt = 0; attempt < OutboxEmail.MaxAttempts; attempt++)
        {
            email.RegisterFailedAttempt("SMTP down", Now);
        }

        GetMock<IOutboxEmailRepository>().Setup(repository => repository.GetById(email.Id, CancellationToken)).ReturnsAsync(email);

        await Sut.Handle(new RetryOutboxEmailCommand(email.Id), CancellationToken);

        Assert.AreEqual(OutboxEmailStatus.Pending, email.Status);
        VerifyCommitted();
    }

    [TestMethod]
    public async Task HandleThrowsWhenTheEmailHasNotFailed()
    {
        var email = OutboxEmail.Queue("ana@example.com", EmailTemplateCode.OrderPaid, "es", "{}");
        GetMock<IOutboxEmailRepository>().Setup(repository => repository.GetById(email.Id, CancellationToken)).ReturnsAsync(email);

        await Assert.ThrowsExceptionAsync<ComgasException>(() => Sut.Handle(new RetryOutboxEmailCommand(email.Id), CancellationToken));

        VerifyNotCommitted();
    }

    [TestMethod]
    public async Task HandleThrowsWithoutCommand()
    {
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }
}
