namespace DomusMind.Modules.Lists.Contracts;

public sealed record ReorderListItemsRequest(IReadOnlyList<Guid> ItemIds);
