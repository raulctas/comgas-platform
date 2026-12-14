using Comgas.BuildingBlocks.Application.Behaviors;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Testing;
using Microsoft.Extensions.Logging;
using Moq;

namespace Comgas.BuildingBlocks.Tests.Application;

[TestClass]
public sealed class TestLoggingBehavior : ComgasTesterBase<LoggingBehavior>
{
    public TestLoggingBehavior()
    {
        GetMock<ILogger<LoggingBehavior>>().Setup(logger => logger.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
    }

    public static IEnumerable<object[]> ExpectedErrors =>
    [
        [new ComgasException(ComgasErrorType.EntityCannotBeDeleted, "Cannot delete.")],
        [new NotFoundException("Order", 1)],
        [new ForbiddenException()],
        [new ConcurrentUpdateException("Order", 1)],
        [new UnauthenticatedException()],
    ];

    [TestMethod]
    public async Task HandleReturnsResultAndLogsStartAndEnd()
    {
        var result = await Sut.Handle(new PingCommand("secret"), () => Task.FromResult<object?>("done"), CancellationToken);

        Assert.AreEqual("done", result);
        VerifyLogged(LogLevel.Information, "UseCaseStarted", null);
        VerifyLogged(LogLevel.Information, "UseCaseFinished", null);
    }

    [TestMethod]
    public async Task HandleLogsOnlyTheUseCaseName()
    {
        await Sut.Handle(new PingCommand("secret"), () => Task.FromResult<object?>(null), CancellationToken);

        GetMock<ILogger<LoggingBehavior>>().Verify(
            logger => logger.Log(
                It.IsAny<LogLevel>(),
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("secret", StringComparison.Ordinal)),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Never());
    }

    [TestMethod]
    [DynamicData(nameof(ExpectedErrors))]
    public async Task HandleLogsRejectionAndRethrowsWhenErrorIsExpected(Exception error)
    {
        Exception? thrown = null;
        try
        {
            await Sut.Handle(new PingCommand("x"), () => Task.FromException<object?>(error), CancellationToken);
        }
        catch (Exception exception)
        {
            thrown = exception;
        }

        Assert.AreSame(error, thrown);
        VerifyLogged(LogLevel.Warning, "UseCaseRejected", error);
    }

    [TestMethod]
    public async Task HandleLogsFailureAndRethrowsWhenErrorIsUnexpected()
    {
        var error = new InvalidOperationException("Database is down.");

        var thrown = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => Sut.Handle(new PingCommand("x"), () => Task.FromException<object?>(error), CancellationToken));

        Assert.AreSame(error, thrown);
        VerifyLogged(LogLevel.Error, "UseCaseFailed", error);
    }

    [TestMethod]
    public async Task HandleThrowsWhenArgumentsAreNull()
    {
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, () => Task.FromResult<object?>(null), CancellationToken));
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(new PingCommand("x"), null!, CancellationToken));
    }

    private void VerifyLogged(LogLevel level, string eventName, Exception? exception) =>
        GetMock<ILogger<LoggingBehavior>>().Verify(
            logger => logger.Log(
                level,
                It.Is<EventId>(eventId => eventId.Name == eventName),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains(nameof(PingCommand), StringComparison.Ordinal)),
                exception,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once());
}
