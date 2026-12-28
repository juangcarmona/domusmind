namespace DomusMind.Modules.Lists.Contracts;

public sealed record ClearItemTemporalResponse(
    Guid ItemId,
    DateTime UpdatedAtUtc);
