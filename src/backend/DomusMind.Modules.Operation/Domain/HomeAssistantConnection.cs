namespace DomusMind.Modules.Operation.Domain;

// A connection is one installation. Credentials and addresses are held by private infrastructure.
internal sealed class HomeAssistantConnection
{
    private readonly List<HomeAssistantOperation> operations = [];
    private readonly List<HomeAssistantEntity> entities = [];
    private HomeAssistantConnection() { }
    private HomeAssistantConnection(Guid id, Guid homeId, string name) => (Id, HomeId, Name) = (id, homeId, name);
    public Guid Id { get; private set; }
    public Guid HomeId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public bool Configured { get; private set; }
    public bool Enabled { get; private set; }
    // A household manager opens the home to linked members (BR-HOME-ACCESS); closing it withdraws every read.
    public bool OpenedToFamily { get; private set; }
    public Guid? AssignedFamilyId { get; private set; }
    // The operator assigns the connection; opening never claims it.
    public Guid? OpenedFamilyId { get; private set; }
    public Guid? OpenedByMemberId { get; private set; }
    public DateTimeOffset? OpenedAt { get; private set; }
    public string? OpenedDisclosureRevision { get; private set; }
    public long Revision { get; private set; }
    public IReadOnlyCollection<HomeAssistantOperation> Operations => operations;
    public IReadOnlyCollection<HomeAssistantEntity> Entities => entities;
    public IReadOnlyCollection<HomeEntityCoverage> Coverage => entities.Select(entity => new HomeEntityCoverage(entity.EntityId, entity.Classified && entity.Present && Configured && Enabled && !entity.Restricted && CanUse("read-state"), entity.Reason(Configured, Enabled) ?? (CanUse("read-state") ? null : "Operation unavailable"))).ToArray();

    public static HomeAssistantConnection Create(Guid id, Guid homeId, string name)
    {
        if (id == Guid.Empty || homeId == Guid.Empty || string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Connection identity and name are required.");
        return new(id, homeId, name);
    }

    public void SetConfigured(bool value) { Configured = value; Revision++; }
    public void SetEnabled(bool value) { Enabled = value; Revision++; }
    public void AssignToFamily(Guid familyId)
    {
        if (familyId == Guid.Empty) throw new ArgumentException("The household is required.");
        AssignedFamilyId = familyId;
        Revision++;
    }
    public void OpenToFamily(Guid familyId, Guid openedByMemberId, DateTimeOffset at, string? disclosureRevision = null)
    {
        if (familyId == Guid.Empty || openedByMemberId == Guid.Empty) throw new ArgumentException("The household and the manager are required.");
        if (AssignedFamilyId != familyId) throw new InvalidOperationException("The connection is not assigned to this household.");
        if (OpenedToFamily && OpenedFamilyId != familyId) throw new InvalidOperationException("The home is open to another household.");
        OpenedToFamily = true;
        OpenedFamilyId = familyId;
        OpenedByMemberId = openedByMemberId;
        OpenedAt = at;
        OpenedDisclosureRevision = disclosureRevision;
        Revision++;
    }
    public void CloseToFamily()
    {
        OpenedToFamily = false;
        OpenedFamilyId = null;
        OpenedByMemberId = null;
        OpenedAt = null;
        OpenedDisclosureRevision = null;
        Revision++;
    }
    public void ObserveOperation(string key, string definitionHash, bool verified)
    {
        var operation = GetOrCreate(key);
        operation.Observe(definitionHash, verified);
        Revision++;
    }
    public void ReviewOperation(string key, string definitionHash)
    {
        GetOrCreate(key).Review(definitionHash);
        Revision++;
    }
    public void RevokeOperation(string key)
    {
        GetOrCreate(key).Revoke();
        Revision++;
    }
    public void ObserveEntity(string entityId)
    {
        ValidateEntityId(entityId);
        var entity = entities.SingleOrDefault(x => x.EntityId == entityId);
        if (entity is null) entities.Add(new HomeAssistantEntity(Id, entityId));
        else entity.SetPresent(true);
        Revision++;
    }
    public void ObserveEntities(IReadOnlyCollection<string> entityIds)
    {
        ArgumentNullException.ThrowIfNull(entityIds);
        foreach (var id in entityIds) ValidateEntityId(id);
        if (entityIds.Count != entityIds.Distinct(StringComparer.Ordinal).Count()) throw new ArgumentException("Duplicate entity identity.", nameof(entityIds));
        foreach (var entity in entities) entity.SetPresent(false);
        foreach (var id in entityIds) ObserveEntity(id);
        Revision++;
    }
    public void ClassifyEntity(string entityId, string room, string kind, bool securityDevice)
    {
        if (string.IsNullOrWhiteSpace(room) || string.IsNullOrWhiteSpace(kind)) throw new ArgumentException("Room and kind are required.");
        var entity = entities.SingleOrDefault(x => x.EntityId == entityId) ?? throw new InvalidOperationException("Entity has not been discovered.");
        entity.Classify(room, kind, securityDevice);
        Revision++;
    }
    public void SaveSuggestedRooms(IReadOnlyDictionary<string, string> rooms)
    {
        var selected = entities.Where(entity => rooms.ContainsKey(entity.EntityId)).ToArray();
        if (selected.Length != rooms.Count || selected.Any(entity => !entity.CanSaveSuggestedRoom)
            || rooms.Values.Any(string.IsNullOrWhiteSpace))
            throw new InvalidOperationException("Every suggested room must belong to an eligible entity.");

        foreach (var entity in selected)
            entity.SetSuggestedRoom(rooms[entity.EntityId]);
        Revision++;
    }
    public void RestrictEntity(string entityId, bool restricted)
    {
        var entity = entities.SingleOrDefault(x => x.EntityId == entityId) ?? throw new InvalidOperationException("Entity has not been discovered.");
        entity.SetRestricted(restricted);
        Revision++;
    }
    private static void ValidateEntityId(string entityId)
    {
        if (string.IsNullOrWhiteSpace(entityId) || entityId.Length > 255) throw new ArgumentException("A bounded entity identity is required.", nameof(entityId));
    }
    public bool CanUse(string key, string? transportDefinition = null) => Configured && Enabled
        && operations.Any(x => x.Key == key && x.CanUse
            && (transportDefinition is null || x.ObservedDefinitionHash == transportDefinition));
    private HomeAssistantOperation GetOrCreate(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Operation key is required.", nameof(key));
        var operation = operations.SingleOrDefault(x => x.Key == key);
        if (operation is not null) return operation;
        operation = new HomeAssistantOperation(Id, key);
        operations.Add(operation);
        return operation;
    }
}

internal sealed class HomeAssistantOperation
{
    private HomeAssistantOperation() { }
    internal HomeAssistantOperation(Guid connectionId, string key) => (ConnectionId, Key) = (connectionId, key);
    public Guid ConnectionId { get; private set; }
    public string Key { get; private set; } = string.Empty;
    public string? ObservedDefinitionHash { get; private set; }
    public string? ReviewedDefinitionHash { get; private set; }
    public bool Authorized { get; private set; }
    public bool Verified { get; private set; }
    public bool CanUse => Authorized && Verified && ObservedDefinitionHash is not null && ObservedDefinitionHash == ReviewedDefinitionHash;
    internal void Observe(string hash, bool verified)
    {
        if (string.IsNullOrWhiteSpace(hash)) throw new ArgumentException("Definition hash is required.", nameof(hash));
        ObservedDefinitionHash = hash;
        Verified = verified;
    }
    internal void Review(string hash)
    {
        if (string.IsNullOrWhiteSpace(hash)) throw new ArgumentException("Definition hash is required.", nameof(hash));
        ReviewedDefinitionHash = hash;
        Authorized = true;
    }
    internal void Revoke() => Authorized = false;
}

internal sealed record HomeEntityCoverage(string EntityId, bool Readable, string? Reason);

internal sealed class HomeAssistantEntity
{
    private HomeAssistantEntity() { }
    internal HomeAssistantEntity(Guid connectionId, string entityId) => (ConnectionId, EntityId, Present) = (connectionId, entityId, true);
    public Guid ConnectionId { get; private set; }
    public string EntityId { get; private set; } = string.Empty;
    public bool Present { get; private set; }
    public bool Classified { get; private set; }
    public string? Room { get; private set; }
    public string? Kind { get; private set; }
    public bool SecurityDevice { get; private set; }
    public bool Restricted { get; private set; }
    // A manager flags security devices. Kinds whose wrong use lets someone in, or whose effects are not known, count as security
    // devices whatever the flag says (TERM-SECURITY-DEVICE: locks, doors, gates, alarms, camera controls, gas, scenes, scripts, groups).
    private static readonly string[] SecurityKinds = ["lock", "door", "gate", "garage", "alarm", "siren", "camera", "gas", "scene", "script", "group", "automation"];
    // The Home Assistant domain counts too, so a mislabelled lock or alarm is still a security device.
    private static readonly string[] SecurityDomains = ["lock.", "alarm_control_panel.", "camera.", "siren.", "scene.", "script.", "automation.", "group."];
    public bool IsSecurity => SecurityDevice || Kind is not null && SecurityKinds.Contains(Kind, StringComparer.OrdinalIgnoreCase)
        || SecurityDomains.Any(d => EntityId.StartsWith(d, StringComparison.OrdinalIgnoreCase));
    internal bool CanEditClassificationInBatch => Present && !Restricted && (Classified || !IsSecurity);
    internal bool CanBatchClassify => CanEditClassificationInBatch && !Classified;
    internal bool CanSaveSuggestedRoom => CanBatchClassify && Room is null;
    internal void SetSuggestedRoom(string room) => Room = room;
    internal void SetPresent(bool value) => Present = value;
    internal void SetRestricted(bool value) => Restricted = value;
    internal void Classify(string room, string kind, bool securityDevice)
    {
        Room = room;
        Kind = kind;
        SecurityDevice = securityDevice;
        Classified = true;
    }
    internal string? Reason(bool configured, bool enabled) => !Present ? "Not discovered" :
        !Classified ? "Unclassified" : !configured ? "Connection not configured" :
        !enabled ? "Connection disabled" : Restricted ? "Restricted" : null;
}
