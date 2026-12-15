using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Domain.Events;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Comgas.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// Guarda los cambios de un caso de uso en una sola transacción:
/// 1. despacha los eventos eager (antes de guardar);
/// 2. rellena la auditoría, impide los borrados físicos e incrementa Row_Version;
/// 3. guarda, despacha los eventos no eager (sus handlers dejan, por ejemplo, correos en la cola) y guarda otra vez;
/// 4. confirma. Si otro usuario cambió lo mismo, lanza ConcurrentUpdateException (409); si choca con un índice único,
///    DuplicateEntryException (409).
/// </summary>
public sealed class UnitOfWork(
    ComgasDbContextBase context,
    IDateTimeProvider clock,
    IUserContextProvider user,
    IDomainEventDispatcher dispatcher) : IUnitOfWork
{
    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        await dispatcher.Dispatch(PendingEvents(eager: true), eager: true, cancellationToken);
        PrepareChanges();

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await context.SaveChangesAsync(cancellationToken);

            var lateEvents = PendingEvents(eager: false);
            foreach (var aggregate in Aggregates())
            {
                aggregate.ClearDomainEvents();
            }

            await dispatcher.Dispatch(lateEvents, eager: false, cancellationToken);
            PrepareChanges();
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            var entry = exception.Entries[0];
            throw new ConcurrentUpdateException(entry.Metadata.ClrType.Name, KeyOf(entry));
        }
        catch (DbUpdateException exception) when (context.IsDuplicateKey(exception))
        {
            throw new DuplicateEntryException(exception.Entries[0].Metadata.ClrType.Name);
        }
    }

    private List<IHasDomainEvents> Aggregates() =>
        [.. context.ChangeTracker.Entries<IHasDomainEvents>().Select(entry => entry.Entity)];

    private List<IDomainEvent> PendingEvents(bool eager) =>
        [.. Aggregates().SelectMany(aggregate => aggregate.DomainEvents).Where(domainEvent => domainEvent.IsEager == eager)];

    private void PrepareChanges()
    {
        var now = clock.UtcNow;
        var userId = user.UserId;
        foreach (var entry in context.ChangeTracker.Entries().ToList())
        {
            if (entry.State == EntityState.Deleted)
            {
                throw new InvalidOperationException(
                    $"{entry.Metadata.ClrType.Name} cannot be physically deleted: call Delete() so it is deleted logically.");
            }

            if (entry.Entity is IAuditableEntity auditable)
            {
                Audit(entry, auditable, now, userId);
            }

            if (entry.Entity is IHasRowVersion && entry.State == EntityState.Modified)
            {
                var rowVersion = entry.Property(nameof(IHasRowVersion.RowVersion));
                rowVersion.CurrentValue = (int)rowVersion.OriginalValue! + 1;
            }
        }
    }

    private static void Audit(EntityEntry entry, IAuditableEntity auditable, DateTime now, Guid? userId)
    {
        if (entry.State == EntityState.Added)
        {
            auditable.MarkCreated(now, userId);
        }
        else if (entry.State == EntityState.Modified)
        {
            auditable.MarkUpdated(now, userId);

            // Recién borrado con Delete(): aún sin fecha. No vale IsModified, porque Update() marca todas las columnas.
            if (auditable.Deleted && auditable.DeletedAt is null)
            {
                auditable.MarkDeleted(now, userId);
            }
        }
    }

    private static string KeyOf(EntityEntry entry) =>
        string.Join(',', entry.Metadata.FindPrimaryKey()!.Properties.Select(property => entry.Property(property.Name).CurrentValue));
}
