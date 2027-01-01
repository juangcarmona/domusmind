using System.Data.Common;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Auth;

internal sealed class DepartureAccess(DomusMindDbContext db, IRefreshTokenService refreshTokens) : IDepartureAccess
{
    public Task<int?> ActiveVersionAsync(Guid userId, CancellationToken ct) =>
        db.AuthUsers.Where(u => u.UserId == userId && !u.IsDisabled)
            .Select(u => (int?)u.SessionVersion).SingleOrDefaultAsync(ct);

    public async Task<bool> DisableAsync(Guid userId, int version, DbTransaction transaction, CancellationToken ct)
    {
        db.Database.SetDbConnection(transaction.Connection!, contextOwnsConnection: false);
        await db.Database.UseTransactionAsync(transaction, ct);
        var active = db.AuthUsers.Where(u => u.UserId == userId && !u.IsDisabled && u.SessionVersion == version);
        if (await AuthUserRepository.DisableAsync(active, ct) != 1) return false;
        await refreshTokens.RevokeAllForUserAsync(userId, ct);
        return true;
    }
}
