namespace DomusMind.Modules.Platform.Contracts;

public sealed record PersonalAgentDraftView(Guid Id, string Name, string Purpose, Guid Revision, bool CanEdit, string? OwnerName, bool Confirmed = false, string? Portrait = null);
public sealed record PersonalAgentDraftList(bool Child, IReadOnlyList<PersonalAgentDraftView> Drafts);
public sealed record SavePersonalAgentDraft(string? Name, string? Purpose, Guid? Revision, bool AcknowledgedChildDisclosure = false, string? Portrait = null);
