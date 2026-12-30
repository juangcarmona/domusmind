using DomusMind.Modules.Knowledge.Contracts;

namespace DomusMind.Modules.Knowledge.Memory;

/// <summary>
/// The default policy for proposals with a named audience. The caller must pass the household and audience
/// checks before reaching it. Proposals shared with the household require adult authority instead.
/// </summary>
internal sealed class AnyMemberAuthority : IMemoryAcceptanceAuthority
{
    public Task<bool> MayAcceptAsync(Guid memberId, CancellationToken cancellationToken) => Task.FromResult(memberId != Guid.Empty);
}
