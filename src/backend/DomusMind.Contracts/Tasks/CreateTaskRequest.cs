namespace DomusMind.Contracts.Tasks;

public sealed record CreateTaskRequest(
    string Title,
    Guid FamilyId,
    string? Description,
    string? DueDate,
    string? DueTime,
    string? Color,
    Guid? AreaId,
    Guid? AssigneeId = null);
