using DomusMind.Modules.Operation.Contracts;

namespace DomusMind.Modules.Operation;

// Connection identity and authority stay in the core. Transport credentials are never part of these results.
internal sealed class HomeConnection
{
    private readonly Dictionary<string, HomeEntity> entities = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> discoveredOperations = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> reviewedOperations = new(StringComparer.Ordinal);

    private HomeConnection(Guid id, Guid homeId, string name) => (Id, HomeId, Name) = (id, homeId, name);
    public Guid Id { get; }
    public Guid HomeId { get; }
    public string Name { get; }
    public bool Configured { get; private set; } = true;
    public bool Enabled { get; private set; }
    public bool Authorized { get; private set; }
    public bool Verified { get; private set; }
    public long Revision { get; private set; }
    public static HomeConnection Create(Guid id, Guid homeId, string name)
    {
        if (id == Guid.Empty || homeId == Guid.Empty || string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Connection identity and name are required.");
        return new HomeConnection(id, homeId, name);
    }
    public void Enable() { Enabled = true; Revision++; }
    public void Disable() { Enabled = false; Revision++; }
    public void Authorize() { Authorized = true; Revision++; }
    public void Revoke() { Authorized = false; Revision++; }
    public void Verify() { Verified = true; Revision++; }
    public void Discover(string operation, string definitionHash)
    {
        if (string.IsNullOrWhiteSpace(operation) || string.IsNullOrWhiteSpace(definitionHash)) throw new ArgumentException("Operation and definition are required.");
        discoveredOperations[operation] = definitionHash;
        Revision++;
    }
    public void Review(string operation, string definitionHash)
    {
        if (string.IsNullOrWhiteSpace(operation) || string.IsNullOrWhiteSpace(definitionHash)) throw new ArgumentException("Operation and definition are required.");
        reviewedOperations[operation] = definitionHash;
        Revision++;
    }
    public void Classify(string entityId, string room, string kind)
    {
        if (string.IsNullOrWhiteSpace(entityId) || string.IsNullOrWhiteSpace(room) || string.IsNullOrWhiteSpace(kind)) throw new ArgumentException("Classification is required.");
        entities[entityId] = new HomeEntity(entityId, room, kind);
        Revision++;
    }
    public IReadOnlyCollection<HomeEntity> Entities => entities.Values;
    public bool CanRead(string entityId) => Configured && Enabled && Authorized && Verified &&
        entities.ContainsKey(entityId) && discoveredOperations.TryGetValue(entityId, out var current) &&
        reviewedOperations.TryGetValue(entityId, out var reviewed) && reviewed == current;
}

internal sealed record HomeEntity(string EntityId, string Room, string Kind);
internal sealed record HomeObservation(string Value, string? Unit, string Source, DateTimeOffset ObservedAt);
internal interface IHomeReadingAdapter
{
    string? RequiredDefinition => null;
    bool IsConfigured(Guid connectionId) => true;
    bool SupportsEntity(string entityId) => true;
    Task<HomeObservation?> ReadAsync(Guid connectionId, string entityId, CancellationToken cancellationToken);
}
internal enum HomeReadStatus { Available, Ambiguous, Unavailable }
internal sealed record HomeReadResult(HomeReadStatus Status, string? Value = null, string? Unit = null, string? Source = null, DateTimeOffset? ObservedAt = null, TimeSpan? Age = null,
    string? HomeName = null, string? Room = null, string? Kind = null, bool Unreachable = false, IReadOnlyList<string>? Homes = null,
    IReadOnlyList<HomeReadRevision>? Disclosure = null);

internal sealed class HomeReadingService(IEnumerable<HomeConnection> connections, IHomeReadingAdapter adapter)
{
    public async Task<HomeReadResult> ReadAsync(Guid? homeId, string room, string kind, CancellationToken cancellationToken)
    {
        var matches = connections.Where(c => (!homeId.HasValue || c.HomeId == homeId.Value) && c.Enabled && c.Authorized && c.Verified)
            .SelectMany(c => c.Entities.Where(e => string.Equals(e.Room, room, StringComparison.OrdinalIgnoreCase) &&
                                                       string.Equals(e.Kind, kind, StringComparison.OrdinalIgnoreCase))
                .Select(e => (Connection: c, Entity: e))).ToArray();
        if (matches.Length > 1) return new HomeReadResult(HomeReadStatus.Ambiguous);
        if (matches.Length == 0) return new HomeReadResult(HomeReadStatus.Unavailable);
        var (connection, entity) = matches[0];
        if (!connection.CanRead(entity.EntityId)) return new HomeReadResult(HomeReadStatus.Unavailable);
        var revision = connection.Revision;
        HomeObservation? observation;
        try { observation = await adapter.ReadAsync(connection.Id, entity.EntityId, cancellationToken); }
        catch (HttpRequestException) { return new HomeReadResult(HomeReadStatus.Unavailable); }
        if (connection.Revision != revision || !connection.CanRead(entity.EntityId) || observation is null || !string.Equals(observation.Source, entity.EntityId, StringComparison.Ordinal))
            return new HomeReadResult(HomeReadStatus.Unavailable);
        return new HomeReadResult(HomeReadStatus.Available, observation.Value, observation.Unit, observation.Source, observation.ObservedAt);
    }
}
