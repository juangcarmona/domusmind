using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramPairingInvalidator(DomusMindDbContext db, IOptions<TelegramOptions>? options = null) : ITelegramPairingInvalidator
{
    public async Task PauseAsync(Guid pairingId, string reason, CancellationToken ct)
    {
        if (options?.Value.RecoverVerifiedAudienceAfterRestart == true
            && reason is "transport_unavailable" or "stream_unverified")
        {
            await db.Set<TelegramPairingRecord>().Where(x => x.Id == pairingId && x.State == "Verified"
                    && x.AttestedAtUtc != null)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "RecoveryPending")
                    .SetProperty(x => x.Reason, "receiver_revalidating")
                    .SetProperty(x => x.Revision, x => x.Revision + 1), ct);
            return;
        }
        await db.Set<TelegramPairingRecord>().Where(x => x.Id == pairingId && x.State != "Revoked")
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.State, "Paused")
                .SetProperty(x => x.Reason, x => x.State == "Paused" && x.Reason != "receiver_restarted" ? x.Reason : reason)
                .SetProperty(x => x.Generation, x => x.Generation + 1)
                .SetProperty(x => x.Revision, x => x.Revision + 1), ct);
    }
}
