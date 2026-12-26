using Comgas.Application.Business.Payments;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain;
using Comgas.Domain.Common;
using Comgas.Domain.Payments;
using Comgas.Infrastructure.DependencyInjection;
using Comgas.Infrastructure.Payments;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Comgas.Infrastructure.Tests.Payments;

/// <summary>La pasarela simulada: firma lo que notifica y nunca existe en producción.</summary>
[TestClass]
public sealed class TestFakePaymentGateway
{
    [TestMethod]
    [DataRow("comgas_test", "Fake", true)]
    [DataRow("comgas_test", "", false)]
    [DataRow("comgas_production", "Fake", false)]
    [DataRow("COMGAS_PRODUCTION", "Fake", false)]
    [DataRow("comgas_production", "", false)]
    public void ItIsOnlyAvailableWhereItIsConfiguredAndNeverInProduction(string database, string provider, bool expected)
    {
        using var services = Services(database, provider);

        Assert.AreEqual(expected, services.GetRequiredService<IPaymentGateway>().IsAvailable);
    }

    [TestMethod]
    [DataRow("comgas_production", "Fake", "prueba@example.com", "prueba@example.com")]
    [DataRow("comgas_production", "", "prueba@example.com", "prueba@example.com")]
    [DataRow("comgas_production", "", " ", null)]
    [DataRow("comgas_test", "Fake", "prueba@example.com", null)]
    public void OnlyTheTestAccountUsesItWhereItIsNotForEveryone(string database, string provider, string configured, string? expected)
    {
        using var services = Services(database, provider, configured);
        var gateway = services.GetRequiredService<FakePaymentGateway>();
        var payment = Payment.Start(Guid.CreateVersion7(), new Money(42.5m, "USD"), gateway.Provider);

        Assert.AreEqual(expected, gateway.TestAccountEmail);
        Assert.AreEqual(database == "comgas_test", gateway.IsAvailable);
        if (expected is not null)
        {
            var sent = gateway.Notify(payment, true);
            Assert.IsTrue(gateway.ReadNotification(sent.Body, sent.Headers).Succeeded);
        }
    }

    [TestMethod]
    public async Task TheSignedNotificationIsReadAndAnyOtherIsRejected()
    {
        using var services = Services("comgas_test", "Fake");
        var gateway = services.GetRequiredService<FakePaymentGateway>();
        var payment = Payment.Start(Guid.CreateVersion7(), new Money(42.5m, "USD"), gateway.Provider);

        var redirect = await gateway.Start(payment, "ABCDEFGHJK", CancellationToken.None);
        var sent = gateway.Notify(payment, true);
        var read = gateway.ReadNotification(sent.Body, sent.Headers);

        Assert.AreEqual($"/test-payment/{payment.Id}?order=ABCDEFGHJK&amount=42.50&currency=USD", redirect.Url);
        Assert.AreEqual((payment.Id, true, payment.Amount, sent.Body), (read.PaymentId, read.Succeeded, read.Amount, read.Raw));
        Rejected(() => gateway.ReadNotification(sent.Body.Replace("42.5", "1", StringComparison.Ordinal), sent.Headers));
        Rejected(() => gateway.ReadNotification(sent.Body, new Dictionary<string, string>()));
        using var production = Services("comgas_production", "Fake");
        var disabled = production.GetRequiredService<FakePaymentGateway>();
        var forged = disabled.Notify(payment, true);
        Rejected(() => disabled.ReadNotification(forged.Body, forged.Headers));
    }

    private static void Rejected(Action read) =>
        Assert.AreEqual(ComgasErrors.InvalidSignature, Assert.ThrowsException<ComgasException>(read).ErrorType);

    private static ServiceProvider Services(string database, string provider, string? testAccount = null)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Comgas"] = $"Server=localhost;Database={database};User=x;Password=x",
            ["PaymentGateway:Provider"] = provider,
            ["PaymentGateway:TestAccountEmail"] = testAccount,
        }).Build();
        return new ServiceCollection().AddComgasPayments(configuration).BuildServiceProvider();
    }
}
