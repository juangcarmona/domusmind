namespace DomusMind.Modules.Lists.Contracts;

public sealed record AddItemToListRequest(
    string Name,
    string? Quantity,
    string? Note);
