namespace DomusMind.Domain.Tasks;

/// <summary>A change keyed by the original day. A skip has no replacement slot.</summary>
internal sealed record RoutineException(DateOnly OriginalDate, DateOnly? ReplacementDate = null, TimeOnly? ReplacementTime = null,
    TimeOnly? ReplacementEndTime = null);
