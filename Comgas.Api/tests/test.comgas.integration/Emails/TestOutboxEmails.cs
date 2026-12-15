using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.BuildingBlocks.Infrastructure.Persistence.Enumerations;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain.Emails;
using Comgas.Infrastructure.Persistence;
using Comgas.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Moq;

namespace Comgas.Integration.Tests.Emails;

/// <summary>La tabla OutboxEmails y su repositorio contra MySQL.</summary>
[TestClass]
public sealed class TestOutboxEmails : IntegrationTesterBase
{
    private static readonly DateTime Now = new(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public async Task GetReadyToSendReturnsPendingEmailsWhoseRetryHasCome()
    {
        await using var context = await NewDatabase("comgas_outbox_ready");
        var first = Queue("first@example.com");
        var waiting = Queue("waiting@example.com");
        waiting.RegisterFailedAttempt("smtp", Now);
        var retryDue = Queue("due@example.com");
        retryDue.RegisterFailedAttempt("smtp", Now.AddMinutes(-2));
        var sent = Queue("sent@example.com");
        sent.MarkAsSent(Now);
        var last = Queue("last@example.com");
        await Save(context, Now.AddMinutes(-10), first);
        await Save(context, Now.AddMinutes(-9), waiting, retryDue, sent);
        await Save(context, Now.AddMinutes(-8), last);
        var repository = new OutboxEmailRepository(context);

        var ready = await repository.GetReadyToSend(Now, 10, CancellationToken);
        var firstOnly = await repository.GetReadyToSend(Now, 1, CancellationToken);

        CollectionAssert.AreEqual(new[] { "first@example.com", "due@example.com", "last@example.com" }, ready.Select(email => email.RecipientEmail).ToArray());
        Assert.AreEqual("first@example.com", firstOnly.Single().RecipientEmail);
    }

    [TestMethod]
    public async Task OutboxEmailsAreStoredWithTheirStatusAndData()
    {
        await using var context = await NewDatabase("comgas_outbox_columns");
        var email = OutboxEmail.Queue("ana@example.com", EmailTemplateCode.OrderPaid, "en", """{"payerName": "Ana"}""", "0123456789abcdef0123456789abcdef", "invoice");
        await Save(context, Now, email);

        var row = await context.Database
            .SqlQuery<string>($"SELECT CONCAT(ID_Outbox_Email_Status, '|', Template_Code, '|', Language_Code, '|', JSON_EXTRACT(Template_Data, '$.payerName'), '|', Correlation_ID, '|', Attachment_Kind) AS Value FROM OutboxEmails")
            .SingleAsync(CancellationToken);

        Assert.AreEqual("1|order.paid|en|\"Ana\"|0123456789abcdef0123456789abcdef|invoice", row);
    }

    [TestMethod]
    public void HasEnumerationRejectsNullArguments()
    {
        var builder = new ModelBuilder().Entity<OutboxEmail>();

        Assert.ThrowsException<ArgumentNullException>(() => ((EntityTypeBuilder<OutboxEmail>)null!).HasEnumeration(email => email.Status));
        Assert.ThrowsException<ArgumentNullException>(() => builder.HasEnumeration<OutboxEmail, OutboxEmailStatus>(null!));
    }

    private static OutboxEmail Queue(string recipient) => OutboxEmail.Queue(recipient, EmailTemplateCode.OrderPaid, "es", "{}");

    private async Task<ComgasDbContext> NewDatabase(string database)
    {
        var options = new DbContextOptionsBuilder<ComgasDbContext>();
        options.UseComgasMySql(ConnectionString(database));
        var context = new ComgasDbContext(options.Options);
        await context.Database.EnsureDeletedAsync(CancellationToken);
        await context.Database.MigrateAsync(CancellationToken);
        return context;
    }

    private async Task Save(ComgasDbContext context, DateTime at, params OutboxEmail[] emails)
    {
        var clock = new Mock<IDateTimeProvider>();
        clock.SetupGet(provider => provider.UtcNow).Returns(at);
        var unitOfWork = new UnitOfWork(context, clock.Object, Mock.Of<IUserContextProvider>(), Mock.Of<IDomainEventDispatcher>());
        var repository = new OutboxEmailRepository(context);
        foreach (var email in emails)
        {
            repository.Insert(email);
        }

        await unitOfWork.CommitAsync(CancellationToken);
    }
}
