namespace DomusMind.Contracts.Tasks;

/// <param name="Details">The new description and Area, both together. Without it, they stay as they are.</param>
public sealed record RescheduleTaskRequest(string? DueDate, string? DueTime, string? Title, string? Color, TaskDetails? Details = null);

public sealed record TaskDetails(string? Description, Guid? AreaId);
