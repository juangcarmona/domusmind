using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using Npgsql;

namespace DomusMind.Modules.Operation;

internal sealed class HomeClassificationOffers(OperationDbContext db, HomeClassificationPlanner planner, IHomeMembers members,
    IHouseholdProposalAdmission admission, IWorkLeases leases, TimeProvider time, IOptions<HomeActionOptions> options, IHomeClassificationWork? work = null)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    internal sealed record Review(DateTimeOffset ExpiresAt, DateTimeOffset? AppliedAt, bool CanConfirm, IReadOnlyList<ReviewGroup> Homes);
    internal sealed record ReviewGroup(string Home, string Status, IReadOnlyList<HomeClassificationRow> Rows, int NeedsReview);

    internal async Task<HomeClassificationToolResponse?> PrepareAsync(Guid family, AgentPrincipal agent, string[] homes, CancellationToken ct)
    {
        var requester = agent.MemberId;
        if (work is null || !await ManagerAsync(family, requester, ct) || !await admission.IsOpenAsync(family, ct))
            return null;

        var existing = await FindAsync(family, requester, agent.RootId, ct);
        if (existing is not null) return Summary(Decode(existing));
        var snapshot = await planner.ReadAsync(family, homes, ct);
        if (!await ManagerAsync(family, requester, ct) || !await admission.IsOpenAsync(family, ct)
            || !await leases.IsCurrentAsync(agent.ItemId, agent.Generation, ct))
            return null;

        // A request owns one reviewable proposal. Tool retries leave its original preview intact.
        var proposal = new HomeClassificationProposal(agent.RootId, family, requester, Encode(snapshot), time.GetUtcNow() + options.Value.OfferLifetime);
        var now = time.GetUtcNow();
        await db.HomeClassificationProposals.Where(old => old.FamilyId == family && old.UserId == requester
            && old.AppliedAt == null && old.ExpiresAt <= now).ExecuteDeleteAsync(ct);
        db.HomeClassificationProposals.Add(proposal);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.Entry(proposal).State = EntityState.Detached;
            var saved = await FindAsync(family, requester, agent.RootId, ct);
            if (saved is null) throw;
            return Summary(Decode(saved));
        }
        return Summary(snapshot);
    }

    internal async Task<Review?> ReadAsync(Guid family, Guid requester, Guid request, CancellationToken ct)
    {
        if (work is null || !await ManagerAsync(family, requester, ct)
            || !await work.IsReviewableAsync(request, family, requester, ct))
            return null;
        var proposal = await FindAsync(family, requester, request, ct);
        return proposal is null || proposal.ExpiresAt <= time.GetUtcNow() && proposal.AppliedAt is null
            ? null : ToReview(proposal);
    }

    internal async Task<Review> ConfirmAsync(Guid family, Guid requester, Guid request, CancellationToken ct)
    {
        var proposal = await FindAsync(family, requester, request, ct) ?? throw Missing();
        if (work is null || !await ManagerAsync(family, requester, ct) || !await work.IsReviewableAsync(request, family, requester, ct))
            throw Missing();
        if (proposal.AppliedAt is not null) return ToReview(proposal);
        if (proposal.ExpiresAt <= time.GetUtcNow()) throw Stale();

        var snapshot = Decode(proposal);
        var fresh = await planner.ReadAsync(family, snapshot.RequestedHomes.ToArray(), ct);
        if (Encode(fresh) != Encode(snapshot)) throw Stale();
        var groups = snapshot.Groups.Where(group => group.Rows.Count > 0).ToArray();
        if (!CanConfirm(snapshot)) throw Stale();

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (!await admission.LockDecisionAsync(family, tx.GetDbTransaction(), ct)
            || !await work.IsReviewableAsync(request, family, requester, ct) || !await ManagerAsync(family, requester, ct))
            throw Missing();
        await db.Entry(proposal).ReloadAsync(ct);
        if (proposal.AppliedAt is not null) return ToReview(proposal);
        if (proposal.ExpiresAt <= time.GetUtcNow()) throw Stale();

        var ids = groups.Select(group => group.ConnectionId!.Value).ToArray();
        var connections = await db.HomeAssistantConnections.Include(home => home.Entities)
            .Where(home => ids.Contains(home.Id) && home.AssignedFamilyId == family).ToDictionaryAsync(home => home.Id, ct);
        foreach (var group in groups)
        {
            if (!connections.TryGetValue(group.ConnectionId!.Value, out var home)) throw Stale();
            HomeEntityChanges.EnsureRevision(home, group.Revision);
            var eligible = home.Entities.Where(entity => entity.CanBatchClassify).Select(entity => entity.EntityId).ToHashSet(StringComparer.Ordinal);
            if (!eligible.IsSupersetOf(group.Rows.Select(row => row.EntityId))) throw Stale();
            foreach (var row in group.Rows)
                home.ClassifyEntity(row.EntityId, row.Room, row.Kind, securityDevice: false);
        }

        proposal.Apply(time.GetUtcNow());
        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException) { throw Stale(); }
        return ToReview(proposal);
    }

    private async Task<bool> ManagerAsync(Guid family, Guid requester, CancellationToken ct) =>
        await members.FindLinkedAsync(family, requester, ct) is { IsAdult: true, IsManager: true };

    private Task<HomeClassificationProposal?> FindAsync(Guid family, Guid user, Guid id, CancellationToken ct) =>
        db.HomeClassificationProposals.SingleOrDefaultAsync(proposal => proposal.Id == id && proposal.FamilyId == family && proposal.UserId == user, ct);

    private static HomeClassificationToolResponse Summary(HomeClassificationSnapshot snapshot) =>
        new(snapshot.Groups.Select(group => new HomeClassificationToolHome(group.Home, group.Status, group.Rows.Count, group.NeedsReview)).ToArray());

    private static bool CanConfirm(HomeClassificationSnapshot snapshot) =>
        snapshot.Groups.All(group => group.Status == "Ready") && snapshot.Groups.Any(group => group.Rows.Count > 0);

    private static Review ToReview(HomeClassificationProposal proposal)
    {
        var snapshot = Decode(proposal);
        return new(proposal.ExpiresAt, proposal.AppliedAt, proposal.AppliedAt is null && CanConfirm(snapshot),
            snapshot.Groups.Select(group => new ReviewGroup(group.Home, group.Status, group.Rows, group.NeedsReview)).ToArray());
    }

    private static string Encode(HomeClassificationSnapshot snapshot) => JsonSerializer.Serialize(snapshot, Json);
    private static HomeClassificationSnapshot Decode(HomeClassificationProposal proposal) =>
        JsonSerializer.Deserialize<HomeClassificationSnapshot>(proposal.Snapshot, Json)!;

    private static OperationException Missing() => new(OperationCodes.HomeNotFound);
    private static OperationException Stale() => new(OperationCodes.HomeRevisionChanged);
}
