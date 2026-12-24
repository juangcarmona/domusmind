using DomusMind.Modules.Knowledge.Contracts;

namespace DomusMind.Modules.Knowledge.Memory;

/// <summary>
/// The default <see cref="IMemoryAcceptanceAuthority"/>: every signed-in household member may accept a proposal. The product model
/// does not say who holds that authority, so this is the smallest reversible choice (recorded gap); a module that knows better
/// registers its own implementation.
/// </summary>
internal sealed class AnyMemberAuthority : IMemoryAcceptanceAuthority
{
    public Task<bool> MayAcceptAsync(Guid memberId, CancellationToken cancellationToken) => Task.FromResult(memberId != Guid.Empty);
}
