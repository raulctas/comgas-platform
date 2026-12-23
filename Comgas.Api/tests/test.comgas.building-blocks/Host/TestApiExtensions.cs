using System.Text.Json;
using Comgas.BuildingBlocks.Host;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Localization;

namespace Comgas.BuildingBlocks.Tests.Host;

[TestClass]
public sealed class TestApiExtensions
{
    private enum SampleStatus
    {
        ReadyForPickup,
    }

    [TestMethod]
    public void JsonIsCamelCaseWithEnumsAsTextAndUtcInstants()
    {
        var options = new JsonSerializerOptions();
        ApiExtensions.ConfigureJson(options);

        var json = JsonSerializer.Serialize(
            new { PickupAvailableFrom = new DateTime(2026, 12, 15, 9, 0, 0, DateTimeKind.Utc), Status = SampleStatus.ReadyForPickup },
            options);

        Assert.AreEqual("{\"pickupAvailableFrom\":\"2026-12-15T09:00:00Z\",\"status\":\"ReadyForPickup\"}", json);
    }

    [TestMethod]
    public async Task TheRequestLoggingIsOptional()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddComgasApi(builder.Configuration);
        await using var app = builder.Build();
        var calls = 0;

        Assert.AreSame(app, app.UseComgasApi());
        Assert.AreEqual(0, calls);
        app.UseComgasApi(_ => calls++);
        Assert.AreEqual(1, calls);
    }

    [TestMethod]
    public void LocalizationDefaultsToSpanishAndReadsLngThenAcceptLanguage()
    {
        var options = ApiExtensions.LocalizationOptions();

        Assert.AreEqual("es", options.DefaultRequestCulture.Culture.Name);
        CollectionAssert.AreEqual(new[] { "es", "en" }, options.SupportedUICultures!.Select(culture => culture.Name).ToArray());
        Assert.IsInstanceOfType<QueryStringRequestCultureProvider>(options.RequestCultureProviders[0]);
        Assert.AreEqual("lng", ((QueryStringRequestCultureProvider)options.RequestCultureProviders[0]).UIQueryStringKey);
        Assert.IsInstanceOfType<AcceptLanguageHeaderRequestCultureProvider>(options.RequestCultureProviders[1]);
    }
}
