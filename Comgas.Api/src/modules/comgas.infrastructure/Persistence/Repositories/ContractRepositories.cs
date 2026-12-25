using System.Data;
using System.Globalization;
using Comgas.BuildingBlocks.Infrastructure.Persistence;
using Comgas.Domain.Contacts;
using Comgas.Domain.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Comgas.Infrastructure.Persistence.Repositories;

public sealed class ContractRepository(ComgasDbContext context) : EfRepository<Contract>(context), IContractRepository
{
    public Task<Contract?> FindByNumber(ContractNumber number, CancellationToken cancellationToken) =>
        Set.FirstOrDefaultAsync(contract => contract.Number == number, cancellationToken);

    public Task<Contract?> FindByIdempotencyKey(Guid idempotencyKey, CancellationToken cancellationToken) =>
        Set.FirstOrDefaultAsync(contract => contract.IdempotencyKey == idempotencyKey, cancellationToken);

    public Task<Contract?> FindByOwner(Guid userId, CancellationToken cancellationToken) =>
        Set.FirstOrDefaultAsync(contract => contract.OwnerUserId == userId, cancellationToken);
}

public sealed class ContactRepository(ComgasDbContext context) : EfRepository<Contact>(context), IContactRepository
{
    public async Task<IReadOnlyList<Contact>> GetByOwner(Guid userId, CancellationToken cancellationToken) =>
        await Set.Where(contact => contact.OwnerUserId == userId).OrderBy(contact => contact.FullName).ToListAsync(cancellationToken);
}

/// <summary>
/// Siguiente correlativo del año con una sola sentencia atómica: crea la fila del año si no existe y la incrementa con
/// bloqueo de fila (LAST_INSERT_ID(expr) devuelve el valor a esta misma conexión).
/// </summary>
public sealed class ContractNumberSequence(ComgasDbContext context) : IContractNumberSequence
{
    public async Task<int> Next(int year, CancellationToken cancellationToken)
    {
        var connection = context.Database.GetDbConnection();
        var opened = connection.State != ConnectionState.Open;
        if (opened)
        {
            await connection.OpenAsync(cancellationToken);
        }

        object? next;
        try
        {
            await using var command = connection.CreateCommand();
            command.Transaction = context.Database.CurrentTransaction?.GetDbTransaction();
            command.CommandText = """
                INSERT IGNORE INTO `ContractNumberSequences` (`Sequence_Year`, `Last_Value`) VALUES (@year, 0);
                UPDATE `ContractNumberSequences` SET `Last_Value` = LAST_INSERT_ID(`Last_Value` + 1) WHERE `Sequence_Year` = @year;
                SELECT LAST_INSERT_ID();
                """;
            var parameter = command.CreateParameter();
            parameter.ParameterName = "@year";
            parameter.Value = year;
            command.Parameters.Add(parameter);
            next = await command.ExecuteScalarAsync(cancellationToken);
        }
        finally
        {
            if (opened)
            {
                await connection.CloseAsync();
            }
        }

        return Convert.ToInt32(next, CultureInfo.InvariantCulture);
    }
}
