using System.Data.Common;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Operation.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DomusMind.Infrastructure.Operation;

/// <summary>One explicit shared event-log transaction, serialized by preparation identity.</summary>
public sealed class RepositoryPreparationEventTransactions(DomusMindDbContext core) : IRepositoryPreparationEventTransactions
{
    public async Task<IRepositoryPreparationEventTransaction> BeginAsync(Guid preparationId, CancellationToken ct)
    {
        if (preparationId == Guid.Empty || !core.Database.IsRelational() || core.Database.CurrentTransaction is not null)
            throw new InvalidOperationException("Preparation requires its own relational event-log transaction.");
        var transaction = await core.Database.BeginTransactionAsync(ct);
        try
        {
            await core.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({"repository-preparation:" + preparationId.ToString("N")}, 0))", ct);
            return new TransactionScope(core.Database.GetDbConnection(), transaction);
        }
        catch { await transaction.DisposeAsync(); throw; }
    }
    private sealed class TransactionScope(DbConnection connection, IDbContextTransaction transaction) : IRepositoryPreparationEventTransaction
    {
        public DbConnection Connection => connection;
        public DbTransaction Transaction => transaction.GetDbTransaction();
        public Task CommitAsync(CancellationToken ct) => transaction.CommitAsync(ct);
        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
