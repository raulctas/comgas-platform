using Comgas.BuildingBlocks.Domain.Persistence;
using Moq;

namespace Comgas.BuildingBlocks.Testing;

/// <summary>Base de los tests de command handlers: comprueban que se guarda una sola vez (TST-N08).</summary>
public abstract class CommandHandlerTesterBase<THandler> : ComgasTesterBase<THandler>
    where THandler : class
{
    /// <summary>La unidad de trabajo se congela antes de crear el handler, para que VerifyCommitted vea la misma.</summary>
    protected CommandHandlerTesterBase()
    {
        GetMock<IUnitOfWork>();
    }

    protected void VerifyCommitted(Times? times = null) =>
        GetMock<IUnitOfWork>().Verify(unitOfWork => unitOfWork.CommitAsync(CancellationToken), times ?? Times.Once());

    protected void VerifyNotCommitted() =>
        GetMock<IUnitOfWork>().Verify(unitOfWork => unitOfWork.CommitAsync(It.IsAny<CancellationToken>()), Times.Never());
}

/// <summary>Base de los tests de query handlers.</summary>
public abstract class QueryHandlerTesterBase<THandler> : ComgasTesterBase<THandler>
    where THandler : class;
