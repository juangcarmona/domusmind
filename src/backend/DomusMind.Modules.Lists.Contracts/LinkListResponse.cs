namespace DomusMind.Modules.Lists.Contracts;

public sealed record LinkListResponse(
    Guid ListId,
    string LinkedEntityType,
    Guid LinkedEntityId);
