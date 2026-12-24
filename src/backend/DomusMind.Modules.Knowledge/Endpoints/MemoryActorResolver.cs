using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Modules.Knowledge.Endpoints;

/// <summary>
/// Names who acts on memory. The web route acts as the signed-in member. The agent route acts as the session of the live work
/// claim and never as a member it names: a stale token acts as nobody.
/// </summary>
internal sealed class MemoryActorResolver(ICurrentUser currentUser, IWorkRequesters requesters)
{
    /// <summary>A null <paramref name="work"/> means the web route. The result is null when no actor can be named.</summary>
    public async Task<string?> ResolveAsync(WorkTokenSubject? work, CancellationToken cancellationToken)
    {
        if (work is { } token)
            return await requesters.RequesterOfAsync(token.ItemId, token.Generation, cancellationToken) is null ? null : MemoryActors.Session(token.ItemId);
        return currentUser.UserId is { } id ? MemoryActors.Member(id) : null;
    }
}
