namespace DomusMind.Modules.Platform.Contracts;

public sealed record FamilyAgentModel(string Id, IReadOnlyList<string> Tools, IReadOnlyList<string> Delegates, bool Enabled = true);
