namespace DomusMind.Modules.Calendar.Contracts;

public sealed record AddTimelineNoteRequest(Guid FamilyId, string Text, DateOnly Date);
