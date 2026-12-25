using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Comgas.Application.Business.Emails;
using Comgas.Infrastructure.DependencyInjection;
using Comgas.Infrastructure.Emails;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Comgas.Integration.Tests.Emails;

/// <summary>Envío real por SMTP a un Mailpit en Testcontainers, la misma imagen que en el entorno local.</summary>
[TestClass]
public sealed class TestSmtpEmailSender
{
    private const int SmtpPort = 1025;
    private const int ApiPort = 8025;

    private static IContainer? _mailpit;
    private static HttpClient? _mailpitApi;

    private static HttpClient MailpitApi => _mailpitApi!;

    [ClassInitialize]
    public static async Task StartMailpit(TestContext context)
    {
        _mailpit = new ContainerBuilder()
            .WithImage("axllent/mailpit:v1.21.8")
            .WithPortBinding(SmtpPort, true)
            .WithPortBinding(ApiPort, true)
            .WithEnvironment("MP_SMTP_AUTH_ACCEPT_ANY", "1")
            .WithEnvironment("MP_SMTP_AUTH_ALLOW_INSECURE", "1")
            .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(request => request.ForPort(ApiPort).ForPath("/readyz")))
            .Build();
        await _mailpit.StartAsync();
        _mailpitApi = new HttpClient { BaseAddress = new Uri($"http://{_mailpit.Hostname}:{_mailpit.GetMappedPublicPort(ApiPort)}/api/v1/") };
    }

    [ClassCleanup]
    public static async Task StopMailpit()
    {
        _mailpitApi?.Dispose();
        if (_mailpit is not null)
        {
            await _mailpit.DisposeAsync();
        }
    }

    [TestMethod]
    public async Task SendDeliversHtmlTextInlineImagesAndAttachments()
    {
        var sender = Sender(userName: "comgas", replyTo: "atencion@comgas.example");
        var message = new EmailMessage(
            "ana@example.com",
            "Pedido R1 pagado: tu QR de recogida",
            "<p>Hola <strong>Ana</strong></p><img src=\"cid:qr\">",
            "Hola Ana",
            [
                new EmailAttachment("qr.png", "image/png", new byte[] { 137, 80, 78, 71 }, "qr"),
                new EmailAttachment("factura.pdf", "application/pdf", new byte[] { 37, 80, 68, 70 }),
            ]);

        await sender.SendAsync(message, CancellationToken.None);

        var email = await LatestTo("ana@example.com");
        Assert.AreEqual("Pedido R1 pagado: tu QR de recogida", email.GetProperty("Subject").GetString());
        Assert.AreEqual("pedidos@comgas.example", email.GetProperty("From").GetProperty("Address").GetString());
        Assert.AreEqual("Energy Comgas", email.GetProperty("From").GetProperty("Name").GetString());
        Assert.AreEqual("atencion@comgas.example", email.GetProperty("ReplyTo")[0].GetProperty("Address").GetString());
        StringAssert.Matches(email.GetProperty("MessageID").GetString(), new Regex("^[0-9a-f]{32}@comgas\\.example$"));
        StringAssert.Contains(email.GetProperty("HTML").GetString(), "<strong>Ana</strong>");
        StringAssert.Contains(email.GetProperty("Text").GetString(), "Hola Ana");
        Assert.AreEqual("qr", email.GetProperty("Inline")[0].GetProperty("ContentID").GetString());
        Assert.AreEqual("factura.pdf", email.GetProperty("Attachments")[0].GetProperty("FileName").GetString());
    }

    [TestMethod]
    public async Task SendWorksWithoutCredentialsNorReplyTo()
    {
        var sender = Sender(userName: null, replyTo: null);

        await sender.SendAsync(new EmailMessage("luis@example.com", "Sin adjuntos", "<p>Hola</p>", "Hola", []), CancellationToken.None);

        var email = await LatestTo("luis@example.com");
        Assert.AreEqual(0, email.GetProperty("ReplyTo").GetArrayLength());
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => sender.SendAsync(null!, CancellationToken.None));
    }

    [TestMethod]
    public void AddComgasEmailsRegistersTheRendererAndTheSender()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Emails:FromAddress"] = "pedidos@comgas.example",
                ["Emails:WebUrl"] = "https://comgas.example",
                ["Smtp:Host"] = "localhost",
            })
            .Build();
        using var provider = new ServiceCollection().AddComgasEmails(configuration).BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();

        Assert.IsInstanceOfType<EmailTemplateRenderer>(scope.ServiceProvider.GetRequiredService<IEmailRenderer>());
        Assert.IsInstanceOfType<SmtpEmailSender>(scope.ServiceProvider.GetRequiredService<IEmailSender>());
        Assert.AreEqual(587, provider.GetRequiredService<IOptions<SmtpOptions>>().Value.Port);
        Assert.ThrowsException<ArgumentNullException>(() => ((IServiceCollection)null!).AddComgasEmails(configuration));
        Assert.ThrowsException<ArgumentNullException>(() => new ServiceCollection().AddComgasEmails(null!));
    }

    private static SmtpEmailSender Sender(string? userName, string? replyTo) =>
        new(
            Options.Create(new SmtpOptions
            {
                Host = _mailpit!.Hostname,
                Port = _mailpit.GetMappedPublicPort(SmtpPort),
                EnableSsl = false,
                UserName = userName,
                Password = userName is null ? null : "secret",
            }),
            Options.Create(new EmailOptions { FromAddress = "pedidos@comgas.example", ReplyToAddress = replyTo, WebUrl = "https://comgas.example" }));

    private static async Task<JsonElement> LatestTo(string recipient)
    {
        var search = await MailpitApi.GetFromJsonAsync<JsonElement>($"search?query=to:{recipient}");
        var id = search.GetProperty("messages")[0].GetProperty("ID").GetString();
        return await MailpitApi.GetFromJsonAsync<JsonElement>($"message/{id}");
    }
}
