using System.Security.Cryptography;
using System.Text.Json;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>Reads reviewed Home Assistant area links without changing catalogue or access.</summary>
internal sealed class HomeAreaSuggestionsReader(OperationDbContext db, IHomeMembers members,
    HomeAssistantReadTransport transport, IHomeAreaPreviewAdapter areas)
{
    internal async Task<PreviewHomeAreas.Response> ReadAsync(
        Guid familyId, Guid userId, Guid connectionId, long expectedRevision, CancellationToken ct)
    {
        await EnsureManagerAsync(familyId, userId, ct);
        var home = await db.HomeAssistantConnections.AsNoTracking().Include(x => x.Operations).Include(x => x.Entities)
            .SingleOrDefaultAsync(x => x.Id == connectionId && x.AssignedFamilyId == familyId, ct)
            ?? throw new OperationException(OperationCodes.HomeNotFound);
        HomeEntityChanges.EnsureRevision(home, expectedRevision);
        if (!home.Configured || !home.Enabled || !transport.IsConfigured(home.Id))
            throw new OperationException(OperationCodes.HomeConfigurationMissing);
        if (!home.Operations.Any(x => x is { Key: ReviewHomeAreas.Operation, Authorized: true,
            ObservedDefinitionHash: ReviewHomeAreas.Definition, ReviewedDefinitionHash: ReviewHomeAreas.Definition }))
            throw new OperationException(OperationCodes.ReviewDoesNotMatchDefinition);

        var candidates = home.Entities.Where(x => x.Present && !x.Restricted && !x.Classified)
            .ToDictionary(x => x.EntityId, StringComparer.Ordinal);
        if (candidates.Count == 0)
            return new(home.Revision, true, [], [], null);

        IReadOnlyDictionary<string, string>? suggestions;
        try { suggestions = await areas.ListAreaAssignmentsAsync(home.Id, candidates.Keys.ToHashSet(StringComparer.Ordinal), ct); }
        catch (HttpRequestException) { suggestions = null; }

        await EnsureManagerAsync(familyId, userId, ct);
        if (!await db.HomeAssistantConnections.AnyAsync(x => x.Id == home.Id &&
            x.AssignedFamilyId == familyId && x.Revision == home.Revision, ct))
            throw new OperationException(OperationCodes.HomeRevisionChanged);
        if (!transport.IsConfigured(home.Id))
            throw new OperationException(OperationCodes.HomeConfigurationMissing);
        if (suggestions is null)
            return new(home.Revision, false, [], [], null);

        var ids = candidates.Keys.Order(StringComparer.Ordinal).ToArray();
        var assignments = ids.Where(suggestions.ContainsKey)
            .Select(id => new PreviewHomeAreas.Assignment(id, suggestions[id], candidates[id].CanSaveSuggestedRoom))
            .ToArray();
        var savable = assignments.Where(assignment => assignment.CanSaveRoom).ToArray();
        // An optimistic snapshot of the manager's preview, not a permission grant.
        var fingerprint = savable.Length == 0 ? null : Convert.ToHexStringLower(SHA256.HashData(
            JsonSerializer.SerializeToUtf8Bytes(new { home.Id, home.Revision, Rooms = savable })));

        return new(home.Revision, true, assignments, [.. ids.Where(id => !suggestions.ContainsKey(id))], fingerprint);
    }

    private async Task EnsureManagerAsync(Guid familyId, Guid userId, CancellationToken ct)
    {
        if (await members.FindLinkedAsync(familyId, userId, ct) is not { IsManager: true })
            throw new OperationException(OperationCodes.NotAManager);
    }
}
