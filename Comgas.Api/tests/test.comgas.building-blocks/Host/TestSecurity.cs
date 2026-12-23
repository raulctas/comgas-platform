using System.Net;
using System.Security.Claims;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Host;
using Comgas.BuildingBlocks.Host.RateLimiting;
using Comgas.BuildingBlocks.Host.Security;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;

namespace Comgas.BuildingBlocks.Tests.Host;

[TestClass]
public sealed class TestSecurity
{
    [TestMethod]
    public void UserContextIsEmptyWithoutRequest()
    {
        foreach (var principal in new ClaimsPrincipal?[] { null, new() })
        {
            var context = Mock.Of<HttpContext>(http => http.User == principal);
            Assert.IsFalse(new HttpUserContextProvider(Mock.Of<IHttpContextAccessor>(accessor => accessor.HttpContext == context)).IsAuthenticated);
        }

        var user = new HttpUserContextProvider(Mock.Of<IHttpContextAccessor>());

        Assert.IsNull(user.UserId);
        Assert.IsNull(user.Role);
        Assert.IsFalse(user.IsAuthenticated);
        Assert.ThrowsException<UnauthenticatedException>(() => user.GetRequiredUserId());
    }

    [TestMethod]
    public void UserContextIgnoresAnonymousPrincipals()
    {
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, Guid.CreateVersion7().ToString())])) };

        var user = new HttpUserContextProvider(Mock.Of<IHttpContextAccessor>(accessor => accessor.HttpContext == context));

        Assert.IsFalse(user.IsAuthenticated);
        Assert.IsNull(user.UserId);
    }

    [TestMethod]
    public void UserContextReadsTheSessionClaims()
    {
        var userId = Guid.CreateVersion7();
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString()), new Claim(ClaimTypes.Role, "Manager")], "Cookies");
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };

        var user = new HttpUserContextProvider(Mock.Of<IHttpContextAccessor>(accessor => accessor.HttpContext == context));

        Assert.IsTrue(user.IsAuthenticated);
        Assert.AreEqual(userId, user.UserId);
        Assert.AreEqual(UserRole.Manager, user.Role);
        Assert.AreEqual(userId, user.GetRequiredUserId());
    }

    [TestMethod]
    public void UserContextIgnoresMalformedClaims()
    {
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "admin"), new Claim(ClaimTypes.Role, "Root")], "Cookies");
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };

        var user = new HttpUserContextProvider(Mock.Of<IHttpContextAccessor>(accessor => accessor.HttpContext == context));

        Assert.IsTrue(user.IsAuthenticated);
        Assert.IsNull(user.UserId);
        Assert.IsNull(user.Role);
    }

    [TestMethod]
    public void ClientKeyIsTheIpAddressOrUnknown()
    {
        var withIp = new DefaultHttpContext();
        withIp.Connection.RemoteIpAddress = IPAddress.Parse("190.6.80.1");

        Assert.AreEqual("190.6.80.1", RateLimitingServiceCollectionExtensions.ClientKey(withIp));
        Assert.AreEqual("unknown", RateLimitingServiceCollectionExtensions.ClientKey(new DefaultHttpContext()));
    }

    [TestMethod]
    public async Task CorsAllowsOnlyTheConfiguredOrigins()
    {
        var configured = CorsPolicy(new Dictionary<string, string?> { ["Cors:AllowedOrigins:0"] = "https://test.energycomgas.com" });
        var empty = CorsPolicy([]);

        CollectionAssert.AreEqual(new[] { "https://test.energycomgas.com" }, (await configured)!.Origins.ToArray());
        Assert.AreEqual(0, (await empty)!.Origins.Count);
    }

    [TestMethod]
    public void RateLimitingWorksWithAndWithoutConfiguration()
    {
        var configured = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["RateLimiting:SessionsPermitLimit"] = "2" }).Build();

        Assert.IsNotNull(new ServiceCollection().AddComgasRateLimiting(configured));
        Assert.IsNotNull(new ServiceCollection().AddComgasRateLimiting(new ConfigurationBuilder().Build()));
    }

    [TestMethod]
    public void CookiesAreSecureUnlessTheLocalEnvironmentAllowsHttp()
    {
        static IConfiguration Settings(string? allowInsecure) => new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Security:AllowInsecureCookies"] = allowInsecure }).Build();

        Assert.AreEqual(CookieSecurePolicy.Always, SecurityServiceCollectionExtensions.CookieSecurePolicyFrom(null));
        Assert.AreEqual(CookieSecurePolicy.Always, SecurityServiceCollectionExtensions.CookieSecurePolicyFrom(Settings(null)));
        Assert.AreEqual(CookieSecurePolicy.Always, SecurityServiceCollectionExtensions.CookieSecurePolicyFrom(Settings("false")));
        Assert.AreEqual(CookieSecurePolicy.SameAsRequest, SecurityServiceCollectionExtensions.CookieSecurePolicyFrom(Settings("true")));

        var provider = new ServiceCollection().AddLogging().AddComgasSecurity(Settings("true")).BuildServiceProvider();
        Assert.AreEqual(CookieSecurePolicy.SameAsRequest, provider.GetRequiredService<IOptions<AntiforgeryOptions>>().Value.Cookie.SecurePolicy);
    }

    [TestMethod]
    public void ExtensionsRejectNullArguments()
    {
        var configuration = new ConfigurationBuilder().Build();

        Assert.ThrowsException<ArgumentNullException>(() => ((IServiceCollection)null!).AddComgasSecurity());
        Assert.ThrowsException<ArgumentNullException>(() => ((IServiceCollection)null!).AddComgasCors(configuration));
        Assert.ThrowsException<ArgumentNullException>(() => new ServiceCollection().AddComgasCors(null!));
        Assert.ThrowsException<ArgumentNullException>(() => ((IServiceCollection)null!).AddComgasRateLimiting(configuration));
        Assert.ThrowsException<ArgumentNullException>(() => new ServiceCollection().AddComgasRateLimiting(null!));
        Assert.ThrowsException<ArgumentNullException>(() => ((IServiceCollection)null!).AddComgasApi(configuration));
        Assert.ThrowsException<ArgumentNullException>(() => new ServiceCollection().AddComgasApi(null!));
        Assert.ThrowsException<ArgumentNullException>(() => ApiExtensions.UseComgasApi(null!));
        Assert.ThrowsExceptionAsync<ArgumentNullException>(() => new AntiforgeryValidationFilter().OnAuthorizationAsync(null!)).GetAwaiter().GetResult();
    }

    private static async Task<CorsPolicy?> CorsPolicy(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        await using var provider = new ServiceCollection().AddLogging().AddComgasCors(configuration).BuildServiceProvider();
        return await provider.GetRequiredService<ICorsPolicyProvider>().GetPolicyAsync(new DefaultHttpContext(), SecurityServiceCollectionExtensions.CorsPolicyName);
    }
}
