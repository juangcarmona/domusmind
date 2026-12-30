namespace DomusMind.Modules.Calendar.Contracts;

public sealed record AddReminderRequest(int MinutesBefore, bool AtItsOwnTime = false);
