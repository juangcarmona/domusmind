using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Memory;
using DomusMind.Modules.Knowledge.Search;
using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Modules.Knowledge.Endpoints;

internal sealed class MemoryActorResolver(
    ICurrentUser currentUser,
    IUserFamilyAccessReader households,
    IHouseholdReader members,
    IAgentAuthority agents,
    IWorkLeases leases,
    ScopeResolver sources)
{
    public async Task<Outcome<T>> RunAsync<T>(
        WorkTokenSubject? work, AgentMemoryAccess access, Func<MemoryActor, Task<Outcome<T>>> run, CancellationToken cancellationToken)
    {
        var principal = work is not null ? (await agents.DeriveAsync(work, cancellationToken)).Principal : null;
        var account = work is null ? currentUser.UserId : principal?.MemberId;
        if (account is not { } id || id == Guid.Empty
            || await households.GetFamilyIdForUserAsync(id, cancellationToken) is not { } household)
            return OutcomeHttp.NoActor<T>();

        if (work is not null && !Permits(principal))
            return Outcome<T>.Fail(Failure.Forbidden, "memory.work_not_granted");

        var actor = new MemoryActor(work is null ? MemoryActors.Member(id) : MemoryActors.Session(work.ItemId), household, id, CurrentRole, CanReadDocument);
        return await actor.IsCurrentAsync(cancellationToken)
            ? await OutcomeHttp.WhenOpen(() => run(actor))
            : OutcomeHttp.NoActor<T>();

        bool Permits(AgentPrincipal? current) =>
            current is not null && current.MemberId == id && current.Grant.Memory is { } grant
            && grant.HouseholdId == household && (grant.Access & access) == access;

        async Task<bool> CanReadDocument(string sourceId, string version, CancellationToken ct)
        {
            // A work principal names the requester, but does not establish the document audience of a reply.
            if (work is not null)
                return false;
            var scope = await sources.ResolveAsync(new KnowledgeCaller(id), ct);
            return scope.Versions.Contains(new PermittedVersion("documents", sourceId, version));
        }

        async Task<string?> CurrentRole(CancellationToken ct)
        {
            if (work is not null
                && (!Permits((await agents.DeriveAsync(work, ct)).Principal)
                    || !await leases.IsCurrentAsync(work.ItemId, work.Generation, ct)))
                return null;
            if (await households.GetFamilyIdForUserAsync(id, ct) != household)
                return null;
            return (await members.FindMemberByAccountAsync(household, id, ct))?.Role;
        }
    }
}
