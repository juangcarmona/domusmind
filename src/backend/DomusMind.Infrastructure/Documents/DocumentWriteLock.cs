using System.Buffers.Binary;
using DomusMind.Application.Features.Documents;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DomusMind.Infrastructure.Documents;

internal sealed class DocumentWriteLock(DomusMindDbContext db) : IDocumentWriteLock
{
    public async Task<IDocumentWriteTransaction> BeginAsync(Guid familyId, CancellationToken ct)
    {
        var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            // Reserve a module-specific namespace. A key collision only serializes two households.
            var household = BinaryPrimitives.ReadInt32LittleEndian(familyId.ToByteArray());
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({1212436292}, {household})", ct);
            return new Transaction(tx);
        }
        catch
        {
            await tx.DisposeAsync();
            throw;
        }
    }

    public async Task FenceActorAsync(Guid familyId, Guid userId, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""SELECT "UserId" FROM auth_users WHERE "UserId" = {userId} FOR SHARE""", ct);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT id FROM family_members WHERE family_id = {familyId} AND auth_user_id = {userId} FOR SHARE", ct);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT user_id FROM user_family_access WHERE family_id = {familyId} AND user_id = {userId} FOR SHARE", ct);
    }

    private sealed class Transaction(IDbContextTransaction tx) : IDocumentWriteTransaction
    {
        public Task CommitAsync(CancellationToken ct) => tx.CommitAsync(ct);
        public ValueTask DisposeAsync() => tx.DisposeAsync();
    }
}
