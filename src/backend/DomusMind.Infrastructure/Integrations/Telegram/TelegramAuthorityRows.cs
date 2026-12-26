using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal static class TelegramAuthorityRows
{
    internal static async Task LockAsync(DomusMindDbContext db, Guid familyId,
        IReadOnlyList<TelegramIdentityBindingRecord> roster, IReadOnlyList<Guid> managers, CancellationToken ct)
    {
        var bindingIds = roster.Select(x => x.Id).ToArray();
        var userIds = roster.Select(x => x.UserId).Concat(managers).Distinct().ToArray();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT id FROM telegram_identity_bindings WHERE id = ANY({bindingIds}) ORDER BY id FOR SHARE", ct);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT \"UserId\" FROM auth_users WHERE \"UserId\" = ANY({userIds}) ORDER BY \"UserId\" FOR SHARE", ct);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT id FROM family.family_members WHERE auth_user_id = ANY({userIds}) ORDER BY id FOR SHARE", ct);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT user_id FROM user_family_access WHERE user_id = ANY({userIds}) AND family_id = {familyId} ORDER BY user_id FOR SHARE", ct);
    }
}
