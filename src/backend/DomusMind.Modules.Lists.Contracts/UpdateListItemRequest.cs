namespace DomusMind.Modules.Lists.Contracts;

public sealed record UpdateListItemRequest(
    string Name,
    string? Quantity,
    string? Note);
