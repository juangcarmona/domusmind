namespace DomusMind.Modules.Lists.Contracts;

public sealed record ToggleListItemResponse(
    Guid ItemId,
    bool Checked,
    int UncheckedCount);
