using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Host.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging;
using Moq;

namespace Comgas.BuildingBlocks.Tests.Host;

[TestClass]
public sealed class TestExceptionHandlingMiddleware
{
    private readonly Mock<IProblemDetailsService> _problemDetails = new();
    private readonly Mock<ILogger<ExceptionHandlingMiddleware>> _logger = new();
    private ProblemDetailsContext? _written;

    public TestExceptionHandlingMiddleware()
    {
        _logger.Setup(logger => logger.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
        _problemDetails
            .Setup(service => service.WriteAsync(It.IsAny<ProblemDetailsContext>()))
            .Callback<ProblemDetailsContext>(context => _written = context)
            .Returns(ValueTask.CompletedTask);
    }

    [TestMethod]
    public async Task InvokeLetsSuccessfulRequestsThrough()
    {
        var context = new DefaultHttpContext();
        var called = false;

        await Middleware(_ => { called = true; return Task.CompletedTask; }).InvokeAsync(context);

        Assert.IsTrue(called);
        Assert.IsNull(_written);
    }

    [TestMethod]
    public async Task InvokeWritesBusinessErrorsWithCodeAndDetails()
    {
        var context = new DefaultHttpContext();
        var error = new ComgasException(new ComgasErrorType("CylinderLimitExceeded"), "Too many.", new Dictionary<string, object?> { ["max"] = 2 });

        await Middleware(_ => throw error).InvokeAsync(context);

        Assert.AreEqual(400, context.Response.StatusCode);
        Assert.AreEqual("CylinderLimitExceeded", _written!.ProblemDetails.Extensions["code"]);
        Assert.AreEqual("Too many.", _written.ProblemDetails.Detail);
        Assert.IsNotNull(_written.ProblemDetails.Extensions["details"]);
        Assert.AreSame(error, _written.Exception);
        VerifyErrorLogged(Times.Never());
    }

    [TestMethod]
    public async Task InvokeWritesUnknownErrorsAs500WithoutDetails()
    {
        var context = new DefaultHttpContext();

        await Middleware(_ => throw new InvalidOperationException("Database password is wrong.")).InvokeAsync(context);

        Assert.AreEqual(500, context.Response.StatusCode);
        Assert.AreEqual("InternalError", _written!.ProblemDetails.Extensions["code"]);
        Assert.IsNull(_written.ProblemDetails.Detail);
        Assert.IsFalse(_written.ProblemDetails.Extensions.ContainsKey("details"));
        VerifyErrorLogged(Times.Once());
    }

    [TestMethod]
    public async Task InvokeRethrowsWhenTheResponseHasStarted()
    {
        var context = new DefaultHttpContext();
        context.Features.Set<IHttpResponseFeature>(new StartedResponseFeature());

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => Middleware(_ => throw new InvalidOperationException("Too late.")).InvokeAsync(context));
    }

    [TestMethod]
    public async Task InvokeRethrowsWhenTheClientWentAway()
    {
        using var aborted = new CancellationTokenSource();
        await aborted.CancelAsync();
        var context = new DefaultHttpContext { RequestAborted = aborted.Token };

        await Assert.ThrowsExceptionAsync<OperationCanceledException>(
            () => Middleware(_ => throw new OperationCanceledException()).InvokeAsync(context));
    }

    [TestMethod]
    public async Task InvokeNeedsAContext()
    {
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Middleware(_ => Task.CompletedTask).InvokeAsync(null!));
    }

    private ExceptionHandlingMiddleware Middleware(RequestDelegate next) => new(next, _problemDetails.Object, _logger.Object);

    private void VerifyErrorLogged(Times times) =>
        _logger.Verify(
            logger => logger.Log(LogLevel.Error, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<Exception?>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            times);

    private sealed class StartedResponseFeature : HttpResponseFeature
    {
        public override bool HasStarted => true;
    }
}
