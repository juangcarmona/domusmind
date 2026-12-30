using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>
/// The Operation side of <see cref="IHomeConversations"/>: Telegram and the Chats agent tool read homes through it (ADR-0023,
/// ADR-0026). The reading service resolves a unique, classified, unrestricted entity of a home opened to the asker's household,
/// reads it through the bounded adapter and checks authority again before releasing the value.
/// </summary>
internal sealed class HomeConversations(Func<OperationDbContext> contextFactory, IHomeReadingAdapter reading, IHomeMembers members, TimeProvider time) : IHomeConversations
{
    private readonly PersistedHomeReadingService reader = new(contextFactory, reading, new FamilyMemberReadGrant(members, contextFactory), time);

    public async Task<HomeReadAnswer> ReadAsync(HomeAsker asker, HomeReadQuestion question, CancellationToken cancellationToken)
    {
        var result = await reader.ReadAsync(new HomeCaller(asker.FamilyId, asker.UserId), null, question.Room, question.Kind, cancellationToken, question.Home, question.EntityId, question.ConnectionId);
        return result.Status switch
        {
            HomeReadStatus.Available => new(HomeReadOutcome.Available, new HomeReading(result.HomeName!, result.Room!, result.Kind!, result.Value!,
                result.Unit, result.Source!, result.ObservedAt!.Value, result.Age!.Value), Disclosure: result.Disclosure),
            HomeReadStatus.Ambiguous => new(HomeReadOutcome.Ambiguous, Homes: result.Homes, Disclosure: result.Disclosure),
            _ => new(HomeReadOutcome.Unavailable, Reason: result.Unreachable ? HomeUnavailableReason.Unreachable : HomeUnavailableReason.NotAvailable,
                Disclosure: result.Disclosure),
        };
    }

    public async Task<HomeCatalogueAnswer> ListAsync(HomeAsker asker, HomeCatalogueQuery query, CancellationToken ct)
    {
        const int pageSize = 25;
        if (query.Offset is < 0 or > int.MaxValue - pageSize
            || await members.FindLinkedAsync(asker.FamilyId, asker.UserId, ct) is null)
            return new([], [], null, []);

        await using var db = contextFactory();
        var rows = await db.HomeAssistantConnections.AsNoTracking().Include(x => x.Entities).Include(x => x.Operations)
            .Where(x => x.AssignedFamilyId == asker.FamilyId && x.OpenedToFamily && x.OpenedFamilyId == asker.FamilyId)
            .ToListAsync(ct);
        var homes = rows.Where(home => reader.CanRead(home) &&
            (query.Home is null || string.Equals(query.Home, home.Name, StringComparison.OrdinalIgnoreCase))).ToArray();
        if (homes.Length == 0) return new([], [], null, []);
        var disclosure = homes.Select(home => new HomeReadRevision(home.Id, home.Revision)).ToArray();
        var entities = homes.SelectMany(home => home.Entities
                .Where(e => e is { Present: true, Classified: true, Restricted: false, Room: not null, Kind: not null }
                    && reading.SupportsEntity(e.EntityId) && PersistedHomeReadingService.Matches(e, query.Room, query.Kind, null))
                .Select(e => new HomeCatalogueItem(home.Name, e.Room!, e.Kind!, e.EntityId)))
            .Distinct().OrderBy(entity => entity.Home, StringComparer.Ordinal).ThenBy(entity => entity.EntityId, StringComparer.Ordinal)
            .Skip(query.Offset).Take(pageSize + 1).ToArray();
        if (!await IsDisclosureCurrentAsync(asker, disclosure, ct)) return new([], [], null, []);
        return new(homes.Select(x => x.Name).Distinct().Order(StringComparer.Ordinal).ToArray(),
            entities.Take(pageSize).ToArray(), entities.Length > pageSize ? query.Offset + pageSize : null, disclosure);
    }

    public async Task<bool> IsDisclosureCurrentAsync(HomeAsker asker, IReadOnlyList<HomeReadRevision> disclosure,
        CancellationToken cancellationToken) =>
        await members.FindLinkedAsync(asker.FamilyId, asker.UserId, cancellationToken) is not null &&
        await reader.IsDisclosureCurrentAsync(new HomeCaller(asker.FamilyId, asker.UserId), disclosure, cancellationToken);
}
