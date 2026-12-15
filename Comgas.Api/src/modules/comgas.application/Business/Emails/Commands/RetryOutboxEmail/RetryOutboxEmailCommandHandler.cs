using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain.Emails;

namespace Comgas.Application.Business.Emails.Commands.RetryOutboxEmail;

public sealed class RetryOutboxEmailCommandHandler(IUnitOfWork unitOfWork, IOutboxEmailRepository outboxEmails)
    : CommandHandler<RetryOutboxEmailCommand>(unitOfWork)
{
    public override async Task Handle(RetryOutboxEmailCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var email = await outboxEmails.GetById(command.OutboxEmailId, cancellationToken);
        email.Retry();
        await UnitOfWork.CommitAsync(cancellationToken);
    }
}
