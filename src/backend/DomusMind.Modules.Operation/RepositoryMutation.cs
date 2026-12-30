using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>Serialize one repository aggregate; its state, events and queue reaction share the event-log transaction.</summary>
internal sealed class RepositoryMutation(OperationDbContext operation, IRepositoryEventTransactions? transactions = null)
{
    internal async Task<Mutation> BeginAsync(Guid id, CancellationToken ct)
    {
        if (transactions is null || operation.Database.CurrentTransaction is not null)
            throw new InvalidOperationException("Repository mutation requires its own relational event-log transaction.");
        var transaction = await transactions.BeginAsync(id, ct);
        try
        {
            operation.Database.SetDbConnection(transaction.Connection, contextOwnsConnection: false);
            await operation.Database.UseTransactionAsync(transaction.Transaction, ct);
            return new(transaction, operation);
        }
        catch { await transaction.DisposeAsync(); throw; }
    }

    internal sealed class Mutation(IRepositoryEventTransaction transaction, OperationDbContext operation) : IAsyncDisposable
    {
        internal Task CommitAsync(CancellationToken ct) => transaction.CommitAsync(ct);
        public async ValueTask DisposeAsync()
        {
            await operation.Database.UseTransactionAsync(null);
            await transaction.DisposeAsync();
        }
    }
}
