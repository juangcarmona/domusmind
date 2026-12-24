using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.Memory;

namespace DomusMind.Modules.Knowledge.Handoffs;

/// <summary>Seals a handoff that lists exact entries for a named recipient, and replaces it with a corrected version.</summary>
internal sealed class HandoffSender
{
    public HandoffSender(KnowledgeDbContext db, TimeProvider clock)
    {
    }

    public Task<Outcome<HandoffSealed>> SealAsync(string sender, SealHandoffRequest request, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Outcome<HandoffSealed>> CorrectAsync(string sender, Guid id, CorrectHandoffRequest request, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
