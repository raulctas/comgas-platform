using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Comgas.Host.Tests;

/// <summary>Lo transversal de la API: errores, JSON, antiforgery, idiomas, correlación, sesión, políticas, límites, CORS y salud.</summary>
[TestClass]
public sealed class TestApi
{
    private static readonly ComgasApiFactory Factory = new();

    [ClassCleanup]
    public static async Task DisposeFactory() => await Factory.DisposeAsync();

    [TestMethod]
    public async Task BusinessErrorsAreProblemDetailsWithCodeDetailsAndTraceId()
    {
        using var client = Factory.CreateHttpsClient();

        using var response = await client.GetAsync(new Uri("probe/errors/business", UriKind.Relative));

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode, await response.Content.ReadAsStringAsync());
        var problem = await Problem(response);
        Assert.AreEqual("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        Assert.AreEqual("CylinderLimitExceeded", problem.GetProperty("code").GetString());
        Assert.AreEqual(2, problem.GetProperty("details").GetProperty("max").GetInt32());
        Assert.AreEqual("La solicitud no es válida.", problem.GetProperty("title").GetString());
        Assert.AreEqual(response.Headers.GetValues("X-Correlation-Id").Single(), problem.GetProperty("traceId").GetString());
    }

    [TestMethod]
    [DataRow("not-found", HttpStatusCode.NotFound, "NotFound")]
    [DataRow("forbidden", HttpStatusCode.Forbidden, "Forbidden")]
    [DataRow("unauthenticated", HttpStatusCode.Unauthorized, "Unauthenticated")]
    [DataRow("conflict", HttpStatusCode.Conflict, "ConcurrentUpdate")]
    [DataRow("duplicated", HttpStatusCode.Conflict, "Duplicated")]
    [DataRow("crash", HttpStatusCode.InternalServerError, "InternalError")]
    public async Task KnownErrorsHaveTheirStatusAndCode(string kind, HttpStatusCode status, string code)
    {
        using var client = Factory.CreateHttpsClient();

        using var response = await client.GetAsync(new Uri($"probe/errors/{kind}", UriKind.Relative));
        var body = await response.Content.ReadAsStringAsync();

        Assert.AreEqual(status, response.StatusCode, body);
        Assert.AreEqual(code, JsonDocument.Parse(body).RootElement.GetProperty("code").GetString());
        Assert.IsFalse(body.Contains("Password", StringComparison.Ordinal), "Unexpected errors must not leak details.");
    }

    [TestMethod]
    public async Task FrameworkErrorsAreProblemDetailsToo()
    {
        using var client = Factory.CreateHttpsClient();

        using var notFound = await client.GetAsync(new Uri("does-not-exist", UriKind.Relative));
        using var notAllowed = await client.DeleteAsync(new Uri("antiforgery-token", UriKind.Relative));

        Assert.AreEqual(HttpStatusCode.NotFound, notFound.StatusCode);
        Assert.AreEqual("NotFound", (await Problem(notFound)).GetProperty("code").GetString());
        Assert.AreEqual(HttpStatusCode.MethodNotAllowed, notAllowed.StatusCode);
        Assert.AreEqual("MethodNotAllowed", (await Problem(notAllowed)).GetProperty("code").GetString());
    }

    [TestMethod]
    public async Task TitlesFollowTheRequestLanguage()
    {
        using var client = Factory.CreateHttpsClient();
        using var english = new HttpRequestMessage(HttpMethod.Get, "probe/errors/not-found");
        english.Headers.AcceptLanguage.ParseAdd("en-US");

        using var byQuery = await client.GetAsync(new Uri("probe/errors/not-found?lng=en", UriKind.Relative));
        using var byHeader = await client.SendAsync(english);
        using var byDefault = await client.GetAsync(new Uri("probe/errors/not-found", UriKind.Relative));

        Assert.AreEqual("It was not found.", (await Problem(byQuery)).GetProperty("title").GetString());
        Assert.AreEqual("It was not found.", (await Problem(byHeader)).GetProperty("title").GetString());
        Assert.AreEqual("No se ha encontrado.", (await Problem(byDefault)).GetProperty("title").GetString());
    }

    [TestMethod]
    public async Task AValidCorrelationIdIsKept()
    {
        using var client = Factory.CreateHttpsClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "probe/errors/not-found");
        request.Headers.Add("X-Correlation-Id", "0123456789abcdef0123456789abcdef");

        using var response = await client.SendAsync(request);

        Assert.AreEqual("0123456789abcdef0123456789abcdef", response.Headers.GetValues("X-Correlation-Id").Single());
        Assert.AreEqual("0123456789abcdef0123456789abcdef", (await Problem(response)).GetProperty("traceId").GetString());
    }

    [TestMethod]
    public async Task ChangesNeedTheAntiforgeryToken()
    {
        using var client = Factory.CreateHttpsClient();

        using var withoutToken = await client.PostAsJsonAsync(new Uri("probe/echo", UriKind.Relative), new ProbeRequest("Cruces", 1, ProbeColor.Red));

        Assert.AreEqual(HttpStatusCode.BadRequest, withoutToken.StatusCode, await withoutToken.Content.ReadAsStringAsync());
        Assert.AreEqual("AntiforgeryTokenInvalid", (await Problem(withoutToken)).GetProperty("code").GetString());
    }

    [TestMethod]
    public async Task ServerToServerEndpointsCanSkipTheAntiforgeryToken()
    {
        using var client = Factory.CreateHttpsClient();

        using var response = await client.PostAsync(new Uri("probe/notification", UriKind.Relative), null);

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task OptionsAndHeadDoNotNeedTheAntiforgeryToken()
    {
        using var client = Factory.CreateHttpsClient();

        using var head = await client.SendAsync(new HttpRequestMessage(HttpMethod.Head, "probe/open"));
        using var options = await client.SendAsync(new HttpRequestMessage(HttpMethod.Options, "probe/open"));

        Assert.AreEqual(HttpStatusCode.NoContent, head.StatusCode);
        Assert.AreEqual(HttpStatusCode.NoContent, options.StatusCode);
    }

    [TestMethod]
    public async Task AntiforgeryTokenComesWithASecureStrictCookie()
    {
        using var client = Factory.CreateHttpsClient();

        using var response = await client.GetAsync(new Uri("antiforgery-token", UriKind.Relative));
        var cookie = response.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith("comgas-xsrf=", StringComparison.Ordinal));

        Assert.IsFalse(string.IsNullOrEmpty((await Json(response)).GetProperty("token").GetString()));
        StringAssert.Contains(cookie, "secure");
        StringAssert.Contains(cookie, "samesite=strict");
        StringAssert.Contains(cookie, "httponly");
    }

    [TestMethod]
    public async Task JsonIsCamelCaseWithEnumsAsTextAndUtcInstants()
    {
        using var client = Factory.CreateHttpsClient();
        await AddAntiforgeryToken(client);

        using var response = await client.PostAsync(
            new Uri("probe/echo", UriKind.Relative),
            new StringContent("""{"name":"Cruces","quantity":2,"color":"LightBlue"}""", System.Text.Encoding.UTF8, "application/json"));

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
        Assert.AreEqual("""{"name":"Cruces","color":"LightBlue","receivedAt":"2026-12-15T09:00:00Z"}""", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task ValidationErrorsListEachField()
    {
        using var client = Factory.CreateHttpsClient();
        await AddAntiforgeryToken(client);

        using var response = await client.PostAsJsonAsync(new Uri("probe/echo", UriKind.Relative), new { name = "", quantity = 0, color = "Red" });
        var problem = await Problem(response);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.AreEqual("Validation", problem.GetProperty("code").GetString());
        Assert.IsTrue(problem.GetProperty("errors").TryGetProperty("Name", out _));
        Assert.IsTrue(problem.GetProperty("errors").TryGetProperty("Quantity", out _));
        Assert.IsFalse(string.IsNullOrEmpty(problem.GetProperty("traceId").GetString()));
    }

    [TestMethod]
    public async Task EndpointsWithoutPolicyNeedASession()
    {
        using var client = Factory.CreateHttpsClient();

        using var response = await client.GetAsync(new Uri("probe/me", UriKind.Relative));

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.AreEqual("Unauthenticated", (await Problem(response)).GetProperty("code").GetString());
    }

    [TestMethod]
    [DataRow("Customer", HttpStatusCode.NoContent, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    [DataRow("Manager", HttpStatusCode.Forbidden, HttpStatusCode.NoContent, HttpStatusCode.Forbidden)]
    [DataRow("AdministrativeDirector", HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    [DataRow("Administrator", HttpStatusCode.Forbidden, HttpStatusCode.NoContent, HttpStatusCode.NoContent)]
    public async Task PoliciesFollowTheRole(string role, HttpStatusCode customer, HttpStatusCode management, HttpStatusCode administration)
    {
        using var client = Factory.CreateHttpsClient();
        using var signIn = await client.GetAsync(new Uri($"probe/sign-in/{role}", UriKind.Relative));

        using var customerArea = await client.GetAsync(new Uri("probe/customer", UriKind.Relative));
        using var managementArea = await client.GetAsync(new Uri("probe/management", UriKind.Relative));
        using var administrationArea = await client.GetAsync(new Uri("probe/administration", UriKind.Relative));
        var me = await Json(await client.GetAsync(new Uri("probe/me", UriKind.Relative)));

        Assert.AreEqual(customer, customerArea.StatusCode);
        Assert.AreEqual(management, managementArea.StatusCode);
        Assert.AreEqual(administration, administrationArea.StatusCode);
        Assert.AreEqual(role, me.GetProperty("role").GetString());
        Assert.IsTrue(me.GetProperty("isAuthenticated").GetBoolean());
        StringAssert.Contains(signIn.Headers.GetValues("Set-Cookie").Single(), "httponly");
    }

    [TestMethod]
    public async Task ForbiddenAndUnauthenticatedAreProblemDetails()
    {
        using var anonymous = Factory.CreateHttpsClient();
        using var customer = Factory.CreateHttpsClient();
        using var signIn = await customer.GetAsync(new Uri("probe/sign-in/Customer", UriKind.Relative));

        using var unauthenticated = await anonymous.GetAsync(new Uri("probe/management", UriKind.Relative));
        using var forbidden = await customer.GetAsync(new Uri("probe/management", UriKind.Relative));

        Assert.AreEqual("Unauthenticated", (await Problem(unauthenticated)).GetProperty("code").GetString());
        Assert.AreEqual("Forbidden", (await Problem(forbidden)).GetProperty("code").GetString());
    }

    [TestMethod]
    public async Task LoginIsLimitedByItsOwnPolicy()
    {
        await using var factory = new ComgasApiFactory { SessionsPermitLimit = "1" };
        using var client = factory.CreateHttpsClient();
        await ComgasApiFactory.RefreshToken(client);
        var form = new { Email = "nadie@example.com", Password = "una contraseña larga" };

        using var first = await client.PostAsJsonAsync(new Uri("sessions", UriKind.Relative), form);
        using var second = await client.PostAsJsonAsync(new Uri("sessions", UriKind.Relative), form);

        Assert.AreNotEqual(HttpStatusCode.TooManyRequests, first.StatusCode);
        Assert.AreEqual(HttpStatusCode.TooManyRequests, second.StatusCode);
    }

    [TestMethod]
    public async Task RateLimitedEndpointsAnswer429WithRetryAfter()
    {
        await using var factory = new ComgasApiFactory { SessionsPermitLimit = "2" };
        using var client = factory.CreateHttpsClient();

        using var first = await client.GetAsync(new Uri("probe/limited", UriKind.Relative));
        using var second = await client.GetAsync(new Uri("probe/limited", UriKind.Relative));
        using var third = await client.GetAsync(new Uri("probe/limited", UriKind.Relative));

        Assert.AreEqual(HttpStatusCode.NoContent, second.StatusCode);
        Assert.AreEqual(HttpStatusCode.TooManyRequests, third.StatusCode);
        Assert.IsTrue(int.Parse(third.Headers.GetValues("Retry-After").Single(), System.Globalization.CultureInfo.InvariantCulture) >= 1);
        Assert.AreEqual("TooManyRequests", (await Problem(third)).GetProperty("code").GetString());
    }

    [TestMethod]
    public async Task CorsAllowsOnlyTheConfiguredOrigin()
    {
        using var client = Factory.CreateHttpsClient();

        using var allowed = await client.SendAsync(Preflight(ComgasApiFactory.AllowedOrigin));
        using var other = await client.SendAsync(Preflight("https://evil.example.com"));

        Assert.AreEqual(ComgasApiFactory.AllowedOrigin, allowed.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.IsFalse(other.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [TestMethod]
    public async Task HealthIsHealthyWithTheDatabase()
    {
        using var client = Factory.CreateHttpsClient();

        using var response = await client.GetAsync(new Uri("health", UriKind.Relative));

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("""{"status":"Healthy","checks":{"database":"Healthy"}}""", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task HealthIsUnhealthyWithoutTheDatabase()
    {
        await using var factory = new ComgasApiFactory("Server=127.0.0.1;Port=1;Database=comgas;User=comgas;Password=comgas;Connection Timeout=2");
        using var client = factory.CreateHttpsClient();

        using var response = await client.GetAsync(new Uri("health", UriKind.Relative));

        Assert.AreEqual(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.AreEqual("""{"status":"Unhealthy","checks":{"database":"Unhealthy"}}""", await response.Content.ReadAsStringAsync());
    }

    private static HttpRequestMessage Preflight(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "probe/echo");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        return request;
    }

    private static async Task AddAntiforgeryToken(HttpClient client)
    {
        using var response = await client.GetAsync(new Uri("antiforgery-token", UriKind.Relative));
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", (await Json(response)).GetProperty("token").GetString());
    }

    private static async Task<JsonElement> Problem(HttpResponseMessage response)
    {
        Assert.AreEqual("application/problem+json", response.Content.Headers.ContentType?.MediaType, await response.Content.ReadAsStringAsync());
        return await Json(response);
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();
}
