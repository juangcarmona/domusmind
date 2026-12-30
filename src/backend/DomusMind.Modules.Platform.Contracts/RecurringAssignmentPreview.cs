namespace DomusMind.Modules.Platform.Contracts;

public sealed record RecurringScheduleRule(IReadOnlyList<DayOfWeek> Days, string AtLocal);

public sealed record RecurringAssignmentPreviewRequest(
    string Agent, string Prompt, string TimeZoneId, IReadOnlyList<RecurringScheduleRule> Schedule,
    IReadOnlyList<string> Sources, string Destination);

public sealed record RecurringAssignmentPreview(
    string Agent, string AgentName, string Prompt, string TimeZoneId,
    IReadOnlyList<RecurringScheduleRule> Schedule, IReadOnlyList<string> Sources,
    string Destination, string Conversation, IReadOnlyList<string> Recipients,
    IReadOnlyList<RecurringAssignmentSlot> Next);

public sealed record RecurringAssignmentSlot(DateOnly LocalDate, DateTimeOffset? DueAt, string? Skipped);

public sealed record ReviewedAssignmentAudience(string Conversation, IReadOnlyList<string> Recipients);

/// <summary>Reads the currently verified group for an Agenda assignment without enabling work or reading Agenda entries.</summary>
public interface IRecurringAgendaAudience
{
    Task<ReviewedAssignmentAudience?> ReviewAsync(Guid household, Guid requester, CancellationToken cancellationToken);
}
