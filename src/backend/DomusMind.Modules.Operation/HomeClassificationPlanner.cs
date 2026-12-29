using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

internal sealed record HomeClassificationRow(string EntityId, string Room, string Kind);
internal sealed record HomeClassificationGroup(string Home, Guid? ConnectionId, long Revision, string Status,
    IReadOnlyList<HomeClassificationRow> Rows, int NeedsReview);
internal sealed record HomeClassificationSnapshot(IReadOnlyList<string> RequestedHomes, IReadOnlyList<HomeClassificationGroup> Groups);

internal sealed class HomeClassificationPlanner(OperationDbContext db, IHomeReadingAdapter reading, IHomeAreaPreviewAdapter registry, IHomeDeviceClassReader catalogue)
{
    internal const int MaximumHomes = 6;
    private static readonly HashSet<string> SensorKinds = new(StringComparer.Ordinal)
    {
        "temperature", "humidity", "pressure", "illuminance", "battery", "power", "energy", "voltage",
        "current", "carbon_dioxide", "pm25", "pm10", "aqi", "sound_pressure", "water", "wind_speed",
    };
    private static readonly HashSet<string> BinaryKinds = new(StringComparer.Ordinal)
    {
        "motion", "occupancy", "presence", "light", "moisture", "vibration",
    };

    internal async Task<HomeClassificationSnapshot> ReadAsync(Guid family, string[] homes, CancellationToken ct)
    {
        var names = homes.Select(name => name.ToUpperInvariant()).ToArray();
        var connections = await db.HomeAssistantConnections.AsNoTracking().Include(home => home.Entities).Include(home => home.Operations)
            .Where(home => home.AssignedFamilyId == family && names.Contains(home.Name.ToUpper())).ToListAsync(ct);
        var groups = await Task.WhenAll(homes.Select(async name =>
        {
            var matches = connections.Where(home => string.Equals(home.Name, name, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matches.Length != 1)
                return new HomeClassificationGroup(name, null, 0, matches.Length == 0 ? "HomeNotFound" : "AmbiguousHome", [], 0);
            return await DescribeAsync(matches[0], ct);
        }));

        return new HomeClassificationSnapshot(homes, groups);
    }

    private async Task<HomeClassificationGroup> DescribeAsync(HomeAssistantConnection home, CancellationToken ct)
    {
        var pending = home.Entities.Where(entity => entity.Present && !entity.Classified && !entity.Restricted).ToArray();
        HomeClassificationGroup Report(string status, HomeClassificationRow[] rows) =>
            new(home.Name, home.Id, home.Revision, status, rows, pending.Length - rows.Length);
        if (!home.Configured || !home.Enabled || !reading.IsConfigured(home.Id)) return Report("ConnectionUnavailable", []);
        if (!ReviewHomeAreas.Reviewed(home, ReviewHomeAreas.Operation, ReviewHomeAreas.Definition)) return Report("AreaReviewRequired", []);
        if (pending.Length == 0) return Report("Ready", []);

        var candidates = pending.Where(entity => entity.CanBatchClassify && CandidateDomain(entity.EntityId)).ToArray();
        if (candidates.Length == 0) return Report("Ready", []);
        IReadOnlyDictionary<string, HomeAreaRegistryEntry> entries;
        try
        {
            entries = await registry.ListAreaAssignmentsAsync(home.Id,
                candidates.Select(entity => entity.EntityId).ToHashSet(StringComparer.Ordinal), includeLabels: false, ct);
        }
        catch (HttpRequestException)
        {
            return Report("RegistryUnavailable", []);
        }

        IReadOnlyDictionary<string, string> catalogueTypes = new Dictionary<string, string>();
        if (home.CanUse(HomeOperatorChanges.Catalogue, HomeOperatorChanges.CatalogueDefinition))
        {
            var missing = candidates.Where(entity => entries.TryGetValue(entity.EntityId, out var metadata)
                    && Kind(entity.EntityId, metadata.DeviceClass) is null && metadata.DeviceClass is null)
                .Select(entity => entity.EntityId).ToHashSet(StringComparer.Ordinal);
            if (missing.Count > 0)
            {
                try { catalogueTypes = await catalogue.ReadDeviceClassesAsync(home.Id, missing, ct); }
                catch (HttpRequestException) { return Report("CatalogueUnavailable", []); }
            }
        }

        var rows = new List<HomeClassificationRow>();
        foreach (var entity in candidates.OrderBy(entity => entity.EntityId, StringComparer.Ordinal))
        {
            if (!entries.TryGetValue(entity.EntityId, out var metadata)) continue;
            var kind = Kind(entity.EntityId, metadata.DeviceClass ?? catalogueTypes.GetValueOrDefault(entity.EntityId));
            if (kind is null) continue;
            if (entity.Room is not null && !string.Equals(entity.Room, metadata.Area, StringComparison.OrdinalIgnoreCase))
                continue;
            rows.Add(new HomeClassificationRow(entity.EntityId, entity.Room ?? metadata.Area, kind));
        }

        return Report("Ready", rows.Take(ClassifyHomeEntities.MaximumBatchSize).ToArray());
    }

    private static bool CandidateDomain(string entityId) =>
        Domain(entityId) is "sensor" or "binary_sensor" or "climate" or "light" or "fan";

    private static string? Kind(string id, string? deviceClass) => Domain(id) switch
    {
        "sensor" when deviceClass is not null && SensorKinds.Contains(deviceClass) => deviceClass,
        "binary_sensor" when deviceClass is not null && BinaryKinds.Contains(deviceClass) => deviceClass,
        "climate" => "thermostat",
        "light" => "light",
        "fan" => "fan",
        _ => null,
    };

    private static string Domain(string entityId)
    {
        var dot = entityId.IndexOf('.');
        return dot > 0 ? entityId[..dot] : "";
    }
}
