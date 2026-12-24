using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.Memory;

namespace DomusMind.Modules.Knowledge.Handoffs;

/// <summary>Opens a handoff for its recipient (complete or incomplete) and records an acknowledgement of one exact version.</summary>
internal sealed class HandoffReceiver
{
    public HandoffReceiver(KnowledgeDbContext db, SourceRecheck recheck, TimeProvider clock)
    {
    }

    public Task<Outcome<HandoffOpening>> OpenAsync(string recipient, Guid id, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Outcome<bool>> AcknowledgeAsync(string recipient, Guid id, int version, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
