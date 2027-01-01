using DomusMind.Modules.Documents.Contracts;
using System.Buffers.Binary;
using DomusMind.Modules.Documents.Persistence;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DomusMind.Infrastructure.Documents;

internal sealed class DocumentWriteLock(DomusMindDbContext core, DocumentsDbContext documents) : IDocumentWriteLock
{
    private const int NamespaceKey = 1212436292;

    public async Task<IDocumentWriteTransaction> BeginAsync(Guid familyId, CancellationToken ct)
    {
        // Hold the explicit connection/session lock through post-commit recovery-ledger writes.
        // Transaction-only locking would allow a later manager's restriction to be overwritten.
        await core.Database.OpenConnectionAsync(ct);
        var household = BinaryPrimitives.ReadInt32LittleEndian(familyId.ToByteArray());
        try
        {
            await core.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_lock({NamespaceKey}, {household})", ct);
            // The Documents context and the core context share one connection. The document transaction is the
            // shared one, so the document rows and the event log entry commit or roll back together.
            var tx = await documents.Database.BeginTransactionAsync(ct);
            await core.Database.UseTransactionAsync(tx.GetDbTransaction(), ct);
            return new Transaction(core, household, tx);
        }
        catch
        {
            try { await core.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_unlock({NamespaceKey}, {household})"); }
            finally { await core.Database.CloseConnectionAsync(); }
            throw;
        }
    }

    public Task FenceActorAsync(Guid familyId, Guid userId, CancellationToken ct) =>
        FenceActorAsync(core, familyId, userId, ct);

    internal static async Task FenceActorAsync(DomusMindDbContext core, Guid familyId, Guid userId, CancellationToken ct)
    {
        await core.Database.ExecuteSqlInterpolatedAsync(
            $"""SELECT "UserId" FROM auth_users WHERE "UserId" = {userId} FOR SHARE""", ct);
        await core.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT id FROM family.family_members WHERE family_id = {familyId} AND auth_user_id = {userId} FOR SHARE", ct);
        await core.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT user_id FROM user_family_access WHERE family_id = {familyId} AND user_id = {userId} FOR SHARE", ct);
    }

    private sealed class Transaction(DomusMindDbContext core, int household, IDbContextTransaction tx) : IDocumentWriteTransaction
    {
        public async Task CommitAsync(CancellationToken ct)
        {
            await tx.CommitAsync(ct);
            // Later reads on the core context in this request must not reuse the completed transaction.
            await core.Database.UseTransactionAsync(null, ct);
        }
        public async ValueTask DisposeAsync()
        {
            try
            {
                await core.Database.UseTransactionAsync(null);
                await tx.DisposeAsync();
            }
            finally
            {
                try { await core.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_unlock({NamespaceKey}, {household})"); }
                finally { await core.Database.CloseConnectionAsync(); }
            }
        }
    }
}
