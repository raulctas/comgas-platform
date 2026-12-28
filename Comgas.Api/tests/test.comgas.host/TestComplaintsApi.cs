using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Comgas.Domain.Emails;
using Comgas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Comgas.Host.Tests;

/// <summary>Quejas y sugerencias. Cada prueba con su base de datos: las cuentan todas.</summary>
[TestClass]
public sealed class TestComplaintsApi
{
    private const string Cruces = "0193e2c0-0003-7000-8000-000000000004";

    [TestMethod]
    public async Task AnyoneCanSendAComplaintAndTheDirectionMarksItAsAnswered()
    {
        await using var factory = await NewFactory("comgas_host_complaints");
        using var visitor = factory.CreateHttpsClient();
        await ComgasApiFactory.RefreshToken(visitor);
        using var client = await factory.CreateCustomerClient();
        var contact = await ComgasApiFactory.NewContact(client);
        var cylinder = await TestOrdersApi.ProductId(client, "cilindro-nuevo-10kg");
        var order = (await Json(await client.PostAsJsonAsync(Relative("orders"), TestOrdersApi.Order(contact, cylinder, 1)), HttpStatusCode.Created)).GetProperty("reservationCode").GetString()!;

        async Task<string> Send(object complaint) =>
            (await Json(await visitor.PostAsJsonAsync(Relative("complaints"), complaint), HttpStatusCode.Created)).GetProperty("trackingCode").GetString()!;
        var suggestion = await Send(new { Type = "Suggestion", Message = "Abrid los domingos.", SenderName = "Luis", SenderEmail = "luis@example.com", LanguageCode = "en" });
        var unknown = await Send(new { Type = "Complaint", PickupPointId = Cruces, ReservationCode = "AAAAAAAAAA", Message = "No me atendieron.", SenderName = "Eva", SenderEmail = "eva@example.com" });
        var complaint = await Send(new { Type = "Complaint", PickupPointId = Cruces, ReservationCode = order.ToLowerInvariant(), Message = "Venía sin tapón.\nY sucio.", SenderName = "Ana", SenderEmail = "ana@example.com" });

        // A quien la envía, sin su texto; al equipo, entera.
        await using var scope = factory.Services.CreateAsyncScope();
        var emails = (await scope.ServiceProvider.GetRequiredService<ComgasDbContext>().Set<OutboxEmail>().AsNoTracking().ToListAsync())
            .Where(email => email.TemplateData.Contains(complaint, StringComparison.Ordinal) || email.TemplateData.Contains(suggestion, StringComparison.Ordinal)).ToList();
        var received = emails.Single(email => email.RecipientEmail == "ana@example.com");
        Assert.AreEqual($"{{\"trackingCode\":\"{complaint}\"}}", received.TemplateData.Replace(" ", string.Empty, StringComparison.Ordinal));
        Assert.AreEqual("en", emails.Single(email => email.RecipientEmail == "luis@example.com").LanguageCode);
        var team = emails.Where(email => email.TemplateCode == EmailTemplateCode.StaffNewComplaint).ToList();
        Assert.AreEqual(2, team.Count);
        var data = JsonDocument.Parse(team.Single(email => email.TemplateData.Contains(complaint, StringComparison.Ordinal)).TemplateData).RootElement;
        Assert.AreEqual(("Queja", order, "ana@example.com"), (data.GetProperty("type").GetString(), data.GetProperty("reservationCode").GetString(), data.GetProperty("senderEmail").GetString()));

        using var director = await SignedIn(factory, "AdministrativeDirector");
        async Task<List<JsonElement>> List(string filter = "") =>
            [.. (await Json(await director.GetAsync(Relative($"management/complaints{filter}")), HttpStatusCode.OK)).GetProperty("items").EnumerateArray()];
        static string[] Codes(IEnumerable<JsonElement> items) => [.. items.Select(item => item.GetProperty("trackingCode").GetString()!)];

        var all = await List();
        CollectionAssert.AreEqual(new[] { complaint, unknown, suggestion }, Codes(all));
        CollectionAssert.AreEqual(new[] { true, false, false }, all.Select(item => item.GetProperty("hasOrder").GetBoolean()).ToArray());
        Assert.AreEqual(order, all[0].GetProperty("reservationCode").GetString());
        Assert.AreEqual(JsonValueKind.Null, all[2].GetProperty("pickupPointName").ValueKind);
        CollectionAssert.AreEqual(new[] { complaint, unknown }, Codes(await List($"?pickupPointId={Cruces}")));

        async Task Mark(string status) =>
            Assert.AreEqual(HttpStatusCode.NoContent, (await director.PutAsJsonAsync(Relative($"management/complaints/{all[0].GetProperty("complaintId").GetString()}/status"), new { Status = status })).StatusCode);
        await Mark("Answered");
        var answered = (await List("?status=Answered")).Single();
        Assert.AreEqual((complaint, "Probe"), (answered.GetProperty("trackingCode").GetString(), answered.GetProperty("answeredByName").GetString()));
        CollectionAssert.AreEqual(new[] { unknown, suggestion }, Codes(await List("?status=Open")));

        var twoDaysAgo = DateTime.UtcNow.AddDays(-2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        Assert.AreEqual(3, (await List($"?from={twoDaysAgo}")).Count);
        Assert.AreEqual(0, (await List($"?to={twoDaysAgo}")).Count);
        Assert.AreEqual(0, (await Json(await director.GetAsync(Relative($"management/complaints/statistics?to={twoDaysAgo}")), HttpStatusCode.OK)).GetArrayLength());
        foreach (var path in new[] { "management/complaints", "management/complaints/statistics" })
        {
            Assert.AreEqual(HttpStatusCode.BadRequest, (await director.GetAsync(Relative($"{path}?from=2026-02-01&to=2026-01-31"))).StatusCode, path);
        }

        var points = (await Json(await director.GetAsync(Relative($"management/complaints/statistics?from={twoDaysAgo}")), HttpStatusCode.OK)).EnumerateArray()
            .Select(point => (point.GetProperty("pickupPointId").GetString(), point.GetProperty("complaintsQuantity").GetInt32(), point.GetProperty("suggestionsQuantity").GetInt32(), point.GetProperty("openQuantity").GetInt32()))
            .ToArray();
        CollectionAssert.AreEqual(new[] { (Cruces, 2, 0, 1), ((string?)null, 0, 1, 1) }, points);

        // Una consulta de Contacto sale en la lista, con su tipo, y no cuenta en los puntos.
        var question = await Send(new { Type = "Contact", Message = "¿Abrís en enero?", SenderName = "Eva", SenderEmail = "eva@example.com" });
        CollectionAssert.AreEqual(new[] { question }, Codes(await List("?type=Contact")));
        CollectionAssert.AreEqual(new[] { question, complaint, unknown, suggestion }, Codes(await List()));
        var counted = await Json(await director.GetAsync(Relative("management/complaints/statistics")), HttpStatusCode.OK);
        Assert.AreEqual(3, counted.EnumerateArray().Sum(point => point.GetProperty("complaintsQuantity").GetInt32() + point.GetProperty("suggestionsQuantity").GetInt32()));
        Assert.AreEqual(2, counted.EnumerateArray().Sum(point => point.GetProperty("openQuantity").GetInt32()));
        var notice = (await scope.ServiceProvider.GetRequiredService<ComgasDbContext>().Set<OutboxEmail>().AsNoTracking().ToListAsync())
            .Single(email => email.TemplateCode == EmailTemplateCode.StaffNewComplaint && email.TemplateData.Contains(question, StringComparison.Ordinal));
        StringAssert.Contains(notice.TemplateData, "Consulta", StringComparison.Ordinal);

        await Mark("Open");
        Assert.AreEqual(4, (await List("?status=Open")).Count);
    }

    [TestMethod]
    public async Task OnlyTheDirectionSeesThemAndWrongOnesAreRejected()
    {
        await using var factory = await NewFactory("comgas_host_complaints_access", messagesPerHour: "7");
        using var visitor = factory.CreateHttpsClient();
        await ComgasApiFactory.RefreshToken(visitor);
        using var manager = await SignedIn(factory, "Manager");
        using var admin = await SignedIn(factory, "Administrator");

        foreach (var path in new[] { "management/complaints", "management/complaints/statistics" })
        {
            Assert.AreEqual(HttpStatusCode.Unauthorized, (await visitor.GetAsync(Relative(path))).StatusCode, path);
            Assert.AreEqual(HttpStatusCode.Forbidden, (await manager.GetAsync(Relative(path))).StatusCode, path);
            Assert.AreEqual(HttpStatusCode.OK, (await admin.GetAsync(Relative(path))).StatusCode, path);
        }

        var status = Relative($"management/complaints/{Guid.NewGuid()}/status");
        Assert.AreEqual(HttpStatusCode.Forbidden, (await manager.PutAsJsonAsync(status, new { Status = "Answered" })).StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync(status, new { Status = "Answered" })).StatusCode);
        Assert.AreEqual(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync(status, new { Status = "Closed" })).StatusCode);

        Task<HttpResponseMessage> Send(string type = "Complaint", string message = "No me atendieron.", string email = "ana@example.com", string? point = null, string? order = null) =>
            visitor.PostAsJsonAsync(Relative("complaints"), new { Type = type, PickupPointId = point, ReservationCode = order, Message = message, SenderName = "Ana", SenderEmail = email });
        Assert.AreEqual(HttpStatusCode.BadRequest, (await Send(type: "Other")).StatusCode);
        Assert.AreEqual(HttpStatusCode.BadRequest, (await Send(message: "Corto")).StatusCode);
        Assert.AreEqual(HttpStatusCode.BadRequest, (await Send(email: "ana")).StatusCode);
        Assert.AreEqual(HttpStatusCode.BadRequest, (await Send(order: "X5J8")).StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, (await Send(point: Guid.NewGuid().ToString())).StatusCode);
        await Json(await Send(), HttpStatusCode.Created);
        await Json(await Send(), HttpStatusCode.Created);
        Assert.AreEqual(HttpStatusCode.TooManyRequests, (await Send()).StatusCode);
    }

    private static Uri Relative(string path) => new(path, UriKind.Relative);

    private static async Task<ComgasApiFactory> NewFactory(string name, string messagesPerHour = "200")
    {
        var database = HostDatabase.For(name);
        await HostAssembly.PrepareDatabase(database);
        return new ComgasApiFactory(database) { PublicMessagesPermitLimit = messagesPerHour };
    }

    private static async Task<HttpClient> SignedIn(ComgasApiFactory factory, string role)
    {
        var client = factory.CreateHttpsClient();
        using var signIn = await client.GetAsync(Relative($"probe/sign-in/{role}"));
        signIn.EnsureSuccessStatusCode();
        await ComgasApiFactory.RefreshToken(client);
        return client;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response, HttpStatusCode expected)
    {
        using (response)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.AreEqual(expected, response.StatusCode, body);
            return JsonDocument.Parse(body).RootElement.Clone();
        }
    }
}
