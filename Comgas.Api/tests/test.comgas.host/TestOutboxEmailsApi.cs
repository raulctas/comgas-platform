using System.Net;
using System.Text.Json;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.Domain.Emails;
using Comgas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Comgas.Host.Tests;

/// <summary>POST ~/management/outbox-emails/{id}/retries.</summary>
[TestClass]
public sealed class TestOutboxEmailsApi
{
    private static readonly ComgasApiFactory Factory = new();

    [ClassCleanup]
    public static void DisposeFactory() => Factory.Dispose();

    [TestMethod]
    public async Task AnAdministratorRetriesAFailedEmail()
    {
        var email = await SaveFailedEmail();
        using var client = await SignedIn("Administrator");

        using var response = await client.PostAsync(new Uri($"management/outbox-emails/{email.Id}/retries", UriKind.Relative), null);

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode, await response.Content.ReadAsStringAsync());
        await using var database = Database();
        Assert.AreEqual(OutboxEmailStatus.Pending, (await database.Set<OutboxEmail>().SingleAsync(saved => saved.Id == email.Id)).Status);
    }

    [TestMethod]
    public async Task RetryingAPendingEmailIsABusinessError()
    {
        var email = await SaveFailedEmail();
        using var client = await SignedIn("Administrator");
        using var first = await client.PostAsync(new Uri($"management/outbox-emails/{email.Id}/retries", UriKind.Relative), null);

        using var second = await client.PostAsync(new Uri($"management/outbox-emails/{email.Id}/retries", UriKind.Relative), null);

        Assert.AreEqual(HttpStatusCode.BadRequest, second.StatusCode);
        StringAssert.Contains(await second.Content.ReadAsStringAsync(), "\"code\":\"OutboxEmailNotFailed\"");
    }

    [TestMethod]
    public async Task UnknownEmailsAreNotFoundAndManagersCannotRetry()
    {
        using var admin = await SignedIn("Administrator");
        using var manager = await SignedIn("Manager");

        using var unknown = await admin.PostAsync(new Uri($"management/outbox-emails/{Guid.CreateVersion7()}/retries", UriKind.Relative), null);
        using var forbidden = await manager.PostAsync(new Uri($"management/outbox-emails/{Guid.CreateVersion7()}/retries", UriKind.Relative), null);

        Assert.AreEqual(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }

    private static async Task<HttpClient> SignedIn(string role)
    {
        var client = Factory.CreateHttpsClient();
        using var signIn = await client.GetAsync(new Uri($"probe/sign-in/{role}", UriKind.Relative));
        using var token = await client.GetAsync(new Uri("antiforgery-token", UriKind.Relative));
        var json = JsonDocument.Parse(await token.Content.ReadAsStringAsync()).RootElement;
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", json.GetProperty("token").GetString());
        return client;
    }

    private static async Task<OutboxEmail> SaveFailedEmail()
    {
        var email = OutboxEmail.Queue("ana@example.com", EmailTemplateCode.OrderPaid, "es", "{}");
        for (var attempt = 0; attempt < OutboxEmail.MaxAttempts; attempt++)
        {
            email.RegisterFailedAttempt("SMTP down", DateTime.UtcNow);
        }

        await using var database = Database();
        database.Add(email);
        var clock = new Mock<IDateTimeProvider>();
        clock.SetupGet(provider => provider.UtcNow).Returns(DateTime.UtcNow);
        await new UnitOfWork(database, clock.Object, Mock.Of<IUserContextProvider>(), Mock.Of<IDomainEventDispatcher>()).CommitAsync(CancellationToken.None);
        return email;
    }

    private static ComgasDbContext Database()
    {
        var options = new DbContextOptionsBuilder<ComgasDbContext>();
        options.UseComgasMySql(HostDatabase.Value);
        return new ComgasDbContext(options.Options);
    }
}
