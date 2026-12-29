namespace DomusMind.Contracts.Tasks;

/// <param name="Until">The day on which the routine is active again by itself. Without it, a person has to resume it.</param>
public sealed record PauseRoutineRequest(DateOnly? Until = null);

public sealed record PauseRoutineResponse(
    Guid RoutineId,
    string Status);
