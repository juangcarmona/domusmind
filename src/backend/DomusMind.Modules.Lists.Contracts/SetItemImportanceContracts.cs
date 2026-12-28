namespace DomusMind.Modules.Lists.Contracts;

public sealed record SetItemImportanceRequest(bool Importance);

public sealed record SetItemImportanceResponse(
    Guid ItemId,
    bool Importance,
    DateTime UpdatedAtUtc);
