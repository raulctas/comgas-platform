using Comgas.BuildingBlocks.Domain.Persistence;

namespace Comgas.Domain.Emails;

public interface IOutboxEmailRepository : IRepository<OutboxEmail>
{
    /// <summary>Los correos Pending que ya se pueden enviar, los más antiguos primero.</summary>
    Task<IReadOnlyList<OutboxEmail>> GetReadyToSend(DateTime now, int maxCount, CancellationToken cancellationToken);
}
