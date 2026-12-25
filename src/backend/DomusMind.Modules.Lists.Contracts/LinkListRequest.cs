namespace DomusMind.Modules.Lists.Contracts;

public sealed record LinkListRequest(
    string LinkedEntityType,
    Guid LinkedEntityId);
