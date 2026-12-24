using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Infrastructure;

namespace DomusMind.Modules.Knowledge.Memory;

/// <summary>Writes memory: record, edit, accept an exact version, withdraw and purge what expired. Memory authorizes nothing.</summary>
internal sealed class MemoryEntries
{
    public MemoryEntries(KnowledgeDbContext db, TimeProvider clock, IMemoryAcceptanceAuthority authority)
    {
    }

    public const int MaxBodyLength = 8000;

    public Task<Outcome<MemoryView>> RecordAsync(string owner, RecordMemoryRequest request, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Outcome<MemoryView>> EditAsync(string owner, Guid id, string body, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Outcome<MemoryView>> AcceptAsync(Guid member, Guid id, int version, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Outcome<bool>> WithdrawAsync(string actor, Guid id, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<int> PurgeExpiredAsync(CancellationToken cancellationToken) => throw new NotImplementedException();
}
