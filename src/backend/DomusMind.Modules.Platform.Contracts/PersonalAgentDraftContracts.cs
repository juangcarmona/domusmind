namespace DomusMind.Modules.Platform.Contracts;

public sealed record PersonalAgentDraftView(Guid Id, string Name, string Purpose, Guid Revision, bool CanEdit, string? OwnerName, bool Confirmed = false, string? Portrait = null, string? AgentType = null);
public sealed record PersonalAgentTypeView(string Id, string Name, string Instructions, IReadOnlyList<string> Tools);
public sealed record PersonalAgentDraftList(bool Child, IReadOnlyList<PersonalAgentDraftView> Drafts, IReadOnlyList<PersonalAgentTypeView>? Types = null);
public sealed record SavePersonalAgentDraft(string? Name, string? Purpose, Guid? Revision, bool AcknowledgedChildDisclosure = false, string? Portrait = null, string? AgentType = null);
