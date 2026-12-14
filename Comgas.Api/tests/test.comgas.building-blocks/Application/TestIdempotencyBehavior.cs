using System.Text.Json;
using Comgas.BuildingBlocks.Application.Behaviors;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Testing;
using Moq;

namespace Comgas.BuildingBlocks.Tests.Application;

[TestClass]
public sealed class TestIdempotencyBehavior : ComgasTesterBase<IdempotencyBehavior>
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private readonly Guid _key = Guid.CreateVersion7();
    private int _nextStepCalls;

    [TestMethod]
    public async Task HandleRunsNextStepWhenRequestIsNotIdempotent()
    {
        var result = await Sut.Handle(new PingCommand("x"), NextStep("done"), CancellationToken);

        Assert.AreEqual("done", result);
        GetMock<IIdempotencyStore>().Verify(store => store.Find(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [TestMethod]
    public async Task HandleRunsAndSavesTheResultWhenKeyIsNew()
    {
        var expected = new SampleResult(Guid.CreateVersion7(), "Cruces");
        SetupPrevious(null);

        var result = await Sut.Handle(new PlaceSampleCommand(_key, "Cruces"), NextStep(expected), CancellationToken);

        Assert.AreSame(expected, result);
        Assert.AreEqual(1, _nextStepCalls);
        GetMock<IIdempotencyStore>().Verify(
            store => store.Save(
                It.Is<IdempotencyRecord>(record =>
                    record.Key == _key &&
                    record.RequestType == typeof(PlaceSampleCommand).FullName &&
                    record.ResultJson == JsonSerializer.Serialize(expected, Web) &&
                    record.CreatedAt == Now),
                CancellationToken),
            Times.Once());
    }

    [TestMethod]
    public async Task HandleSavesAnEmptyResultWhenCommandReturnsNothing()
    {
        SetupPrevious(null);

        await Sut.Handle(new ResendSampleCommand(_key), NextStep(null), CancellationToken);

        GetMock<IIdempotencyStore>().Verify(
            store => store.Save(It.Is<IdempotencyRecord>(record => record.ResultJson == null), CancellationToken),
            Times.Once());
    }

    [TestMethod]
    public async Task HandleReturnsThePreviousResultWithoutRunningAgain()
    {
        var previous = new SampleResult(Guid.CreateVersion7(), "Cruces");
        SetupPrevious(new IdempotencyRecord(_key, typeof(PlaceSampleCommand).FullName!, JsonSerializer.Serialize(previous, Web), Now));

        var result = await Sut.Handle(new PlaceSampleCommand(_key, "Cruces"), NextStep(null), CancellationToken);

        Assert.AreEqual(previous, result);
        Assert.AreEqual(0, _nextStepCalls);
        GetMock<IIdempotencyStore>().Verify(store => store.Save(It.IsAny<IdempotencyRecord>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [TestMethod]
    public async Task HandleReturnsNothingWhenThePreviousResultIsEmpty()
    {
        SetupPrevious(new IdempotencyRecord(_key, typeof(PlaceSampleCommand).FullName!, null, Now));

        var result = await Sut.Handle(new PlaceSampleCommand(_key, "Cruces"), NextStep(null), CancellationToken);

        Assert.IsNull(result);
        Assert.AreEqual(0, _nextStepCalls);
    }

    [TestMethod]
    public async Task HandleReturnsNothingWhenThePreviousCommandHasNoResult()
    {
        SetupPrevious(new IdempotencyRecord(_key, typeof(ResendSampleCommand).FullName!, "{}", Now));

        var result = await Sut.Handle(new ResendSampleCommand(_key), NextStep(null), CancellationToken);

        Assert.IsNull(result);
        Assert.AreEqual(0, _nextStepCalls);
    }

    [TestMethod]
    public async Task HandleThrowsWhenTheKeyWasUsedByAnotherRequest()
    {
        SetupPrevious(new IdempotencyRecord(_key, typeof(ResendSampleCommand).FullName!, null, Now));

        var exception = await Assert.ThrowsExceptionAsync<ComgasException>(
            () => Sut.Handle(new PlaceSampleCommand(_key, "Cruces"), NextStep(null), CancellationToken));

        Assert.AreEqual(ComgasErrorType.IdempotencyKeyReused, exception.ErrorType);
        Assert.AreEqual(0, _nextStepCalls);
    }

    [TestMethod]
    public async Task HandleThrowsWhenArgumentsAreNull()
    {
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, NextStep(null), CancellationToken));
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(new PingCommand("x"), null!, CancellationToken));
    }

    private void SetupPrevious(IdempotencyRecord? previous) =>
        GetMock<IIdempotencyStore>().Setup(store => store.Find(_key, CancellationToken)).ReturnsAsync(previous);

    private Func<Task<object?>> NextStep(object? result) => () =>
    {
        _nextStepCalls++;
        return Task.FromResult(result);
    };
}
