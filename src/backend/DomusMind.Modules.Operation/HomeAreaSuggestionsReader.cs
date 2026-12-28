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
        Guid familyId, Guid userId, Guid connectionId, long expectedRevision, bool includeDisplayLabels, CancellationToken ct)
    {
        await EnsureManagerAsync(familyId, userId, ct);
        var home = await db.HomeAssistantConnections.AsNoTracking().Include(x => x.Operations).Include(x => x.Entities)
            .SingleOrDefaultAsync(x => x.Id == connectionId && x.AssignedFamilyId == familyId, ct)
            ?? throw new OperationException(OperationCodes.HomeNotFound);
        HomeEntityChanges.EnsureRevision(home, expectedRevision);
        if (!home.Configured || !home.Enabled || !transport.IsConfigured(home.Id))
            throw new OperationException(OperationCodes.HomeConfigurationMissing);
        if (!ReviewHomeAreas.Reviewed(home, ReviewHomeAreas.Operation, ReviewHomeAreas.Definition))
            throw new OperationException(OperationCodes.ReviewDoesNotMatchDefinition);

        var candidates = home.Entities.Where(x => x.Present && !x.Restricted && !x.Classified)
            .ToDictionary(x => x.EntityId, StringComparer.Ordinal);
        if (candidates.Count == 0)
            return new(home.Revision, true, [], [], null);

        var labelsReviewed = includeDisplayLabels &&
            ReviewHomeAreas.Reviewed(home, ReviewHomeAreas.LabelsOperation, ReviewHomeAreas.LabelsDefinition);
        IReadOnlyDictionary<string, HomeAreaRegistryEntry>? suggestions;
        try { suggestions = await areas.ListAreaAssignmentsAsync(home.Id, candidates.Keys.ToHashSet(StringComparer.Ordinal), labelsReviewed, ct); }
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
            .Select(id => new PreviewHomeAreas.Assignment(id, suggestions[id].Area, candidates[id].CanSaveSuggestedRoom,
                labelsReviewed && !candidates[id].IsSecurity ? suggestions[id].Display : null))
            .ToArray();
        var savable = assignments.Where(assignment => assignment.CanSaveRoom)
            .Select(assignment => new { assignment.EntityId, assignment.Area }).ToArray();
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
