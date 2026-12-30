using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DomusMind.Modules.Operation;

/// <summary>Serialize one preparation before reading it; its state, events and queue reaction use the same transaction.</summary>
internal sealed class PreparationMutation(OperationDbContext operation, IDomusMindDbContext? core = null)
{
    internal async Task<Mutation> BeginAsync(Guid id, CancellationToken ct)
    {
        if (core is not DbContext context || !context.Database.IsRelational() || context.Database.CurrentTransaction is not null)
            throw new InvalidOperationException("Preparation confirmation requires its own relational event-log transaction.");
        var transaction = await context.Database.BeginTransactionAsync(ct);
        try
        {
            operation.Database.SetDbConnection(context.Database.GetDbConnection(), contextOwnsConnection: false);
            await operation.Database.UseTransactionAsync(transaction.GetDbTransaction(), ct);
            await operation.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({"repository-preparation:" + id.ToString("N")}, 0))", ct);
            return new(transaction, operation);
        }
        catch { await transaction.DisposeAsync(); throw; }
    }

    internal sealed class Mutation(IDbContextTransaction transaction, OperationDbContext operation) : IAsyncDisposable
    {
        internal Task CommitAsync(CancellationToken ct) => transaction.CommitAsync(ct);
        public async ValueTask DisposeAsync()
        {
            await operation.Database.UseTransactionAsync(null);
            await transaction.DisposeAsync();
        }
    }
}
