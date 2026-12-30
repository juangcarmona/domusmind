using System.Data.Common;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Operation.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DomusMind.Infrastructure.Operation;

/// <summary>One explicit shared event-log transaction, serialized by repository aggregate identity.</summary>
public sealed class RepositoryEventTransactions(DomusMindDbContext core) : IRepositoryEventTransactions
{
    public async Task<IRepositoryEventTransaction> BeginAsync(Guid aggregateId, CancellationToken ct)
    {
        if (aggregateId == Guid.Empty || !core.Database.IsRelational() || core.Database.CurrentTransaction is not null)
            throw new InvalidOperationException("Repository mutation requires its own relational event-log transaction.");
        var transaction = await core.Database.BeginTransactionAsync(ct);
        try
        {
            await core.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({"repository-preparation:" + aggregateId.ToString("N")}, 0))", ct);
            return new TransactionScope(core.Database.GetDbConnection(), transaction);
        }
        catch { await transaction.DisposeAsync(); throw; }
    }
    private sealed class TransactionScope(DbConnection connection, IDbContextTransaction transaction) : IRepositoryEventTransaction
    {
        public DbConnection Connection => connection;
        public DbTransaction Transaction => transaction.GetDbTransaction();
        public Task CommitAsync(CancellationToken ct) => transaction.CommitAsync(ct);
        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
