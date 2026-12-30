namespace DomusMind.Modules.Platform.Contracts;

public sealed record FamilyAgentModel(string Id, IReadOnlyList<string> Tools, IReadOnlyList<string> Delegates, bool Enabled = true,
    string? DisplayName = null, bool CanRename = false);

public sealed record RenameFamilyAgent(string? DisplayName);
