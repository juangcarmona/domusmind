namespace DomusMind.Modules.Calendar.Contracts;

public sealed record TimelineNoteItem(Guid TimelineNoteId, string Text, string Date, DateTime CreatedAtUtc);
