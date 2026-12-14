using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramPairingInvalidator(DomusMindDbContext db) : ITelegramPairingInvalidator
{
    public Task PauseAsync(Guid pairingId, string reason, CancellationToken ct) =>
        db.Set<TelegramPairingRecord>().Where(x => x.Id == pairingId && x.State != "Revoked")
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.State, "Paused")
                .SetProperty(x => x.Reason, reason).SetProperty(x => x.Generation, x => x.Generation + 1)
                .SetProperty(x => x.Revision, x => x.Revision + 1), ct);
}
