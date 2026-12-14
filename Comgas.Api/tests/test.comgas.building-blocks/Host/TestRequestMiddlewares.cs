using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Host.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace Comgas.BuildingBlocks.Tests.Host;

[TestClass]
public sealed class TestRequestMiddlewares
{
    [TestMethod]
    public async Task CorrelationKeepsAValidIncomingId()
    {
        var logger = new Mock<ILogger<CorrelationMiddleware>>();
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Correlation-Id"] = "0123456789ABCDEF0123456789abcdef";

        await new CorrelationMiddleware(_ => Task.CompletedTask, logger.Object).InvokeAsync(context);

        Assert.AreEqual("0123456789abcdef0123456789abcdef", context.TraceIdentifier);
        Assert.AreEqual("0123456789abcdef0123456789abcdef", context.Response.Headers["X-Correlation-Id"].ToString());
        logger.Verify(target => target.BeginScope(It.Is<Dictionary<string, object>>(scope => (string)scope["CorrelationId"] == context.TraceIdentifier)));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("not-a-correlation-id")]
    [DataRow("0123456789abcdef0123456789abcdef\nforged log line")]
    public async Task CorrelationCreatesANewIdWhenTheIncomingOneIsMissingOrInvalid(string incoming)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Correlation-Id"] = incoming;

        await new CorrelationMiddleware(_ => Task.CompletedTask, Mock.Of<ILogger<CorrelationMiddleware>>()).InvokeAsync(context);

        StringAssert.Matches(context.TraceIdentifier, new System.Text.RegularExpressions.Regex("^[0-9a-f]{32}$"));
        Assert.AreNotEqual(incoming, context.TraceIdentifier);
    }

    [TestMethod]
    public async Task UserLogContextAddsTheSignedInUser()
    {
        var logger = new Mock<ILogger<UserLogContextMiddleware>>();
        var userId = Guid.CreateVersion7();
        var user = Mock.Of<IUserContextProvider>(provider => provider.UserId == userId);
        var called = false;

        await new UserLogContextMiddleware(_ => { called = true; return Task.CompletedTask; }, logger.Object).InvokeAsync(new DefaultHttpContext(), user);

        Assert.IsTrue(called);
        logger.Verify(target => target.BeginScope(It.Is<Dictionary<string, object>>(scope => (Guid)scope["UserId"] == userId)));
    }

    [TestMethod]
    public async Task UserLogContextAddsNothingWithoutSession()
    {
        var logger = new Mock<ILogger<UserLogContextMiddleware>>();
        var called = false;

        await new UserLogContextMiddleware(_ => { called = true; return Task.CompletedTask; }, logger.Object)
            .InvokeAsync(new DefaultHttpContext(), Mock.Of<IUserContextProvider>());

        Assert.IsTrue(called);
        logger.Verify(target => target.BeginScope(It.IsAny<It.IsAnyType>()), Times.Never());
    }

    [TestMethod]
    public async Task MiddlewaresRejectNullArguments()
    {
        var correlation = new CorrelationMiddleware(_ => Task.CompletedTask, Mock.Of<ILogger<CorrelationMiddleware>>());
        var userLog = new UserLogContextMiddleware(_ => Task.CompletedTask, Mock.Of<ILogger<UserLogContextMiddleware>>());

        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => correlation.InvokeAsync(null!));
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => userLog.InvokeAsync(null!, Mock.Of<IUserContextProvider>()));
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => userLog.InvokeAsync(new DefaultHttpContext(), null!));
    }
}
