using DomusMind.Infrastructure.Documents;
using DomusMind.Modules.Lists.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Persistence;

/// <summary>Enlist the event log and its Lists participant in the work item's transaction.</summary>
public sealed class ShoppingWriteSession(DomusMindDbContext core) : IShoppingWriteSession
{
    public async Task JoinAsync(ListsSession session, Guid family, Guid user, CancellationToken ct)
    {
        core.Database.SetDbConnection(session.Connection, contextOwnsConnection: false);
        await core.Database.UseTransactionAsync(session.Transaction, ct);
        await DocumentWriteLock.FenceActorAsync(core, family, user, ct);
    }
}
