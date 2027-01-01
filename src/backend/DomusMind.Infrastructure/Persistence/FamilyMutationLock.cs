using DomusMind.Application.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DomusMind.Infrastructure.Persistence;

internal sealed class FamilyMutationLock(DomusMindDbContext db) : IFamilyMutationLock
{
    public async Task<IFamilyMutationTransaction> BeginAsync(Guid familyId, Guid userId, CancellationToken ct)
    {
        var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM family.families WHERE id = {familyId} FOR UPDATE", ct);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""SELECT "UserId" FROM auth_users WHERE "UserId" = {userId} FOR SHARE""", ct);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM family.family_members WHERE family_id = {familyId} ORDER BY id FOR UPDATE", ct);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT user_id FROM user_family_access WHERE family_id = {familyId} AND user_id = {userId} FOR SHARE", ct);
            return new Mutation(transaction);
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    private sealed class Mutation(IDbContextTransaction transaction) : IFamilyMutationTransaction
    {
        public Task CommitAsync(CancellationToken ct) => transaction.CommitAsync(ct);
        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
