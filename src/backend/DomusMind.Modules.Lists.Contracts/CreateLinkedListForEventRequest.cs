namespace DomusMind.Modules.Lists.Contracts;

public sealed record CreateLinkedListForEventRequest(
    Guid FamilyId,
    string? Name);
