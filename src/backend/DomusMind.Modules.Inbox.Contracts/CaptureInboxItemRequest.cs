namespace DomusMind.Modules.Inbox.Contracts;

public sealed record CaptureInboxItemRequest(Guid FamilyId, string Text);
