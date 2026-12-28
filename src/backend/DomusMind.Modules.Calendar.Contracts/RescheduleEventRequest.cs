namespace DomusMind.Modules.Calendar.Contracts;

public sealed record RescheduleEventRequest(
    string Date,
    string? Time,
    string? EndDate,
    string? EndTime,
    string? Title,
    string? Description,
    string? Color);
