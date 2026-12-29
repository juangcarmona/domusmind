namespace DomusMind.Modules.Tasks.Contracts;

/// <summary>Reads Tasks data for other modules without exposing the Tasks persistence model.</summary>
public interface ITaskReader
{
    Task<IReadOnlyList<TaskItem>> ListAsync(Guid familyId, TaskListFilter filter, CancellationToken cancellationToken);

    /// <summary>Lists routines of a family ordered by identifier, with their target members.</summary>
    Task<IReadOnlyList<RoutineItem>> ListRoutinesAsync(
        Guid familyId, bool activeOnly, int? limit, CancellationToken cancellationToken);

    /// <summary>
    /// Lists the days of the window, both included, on which the routines of a family occur, ordered by day and routine.
    /// A routine does not occur before it was created nor while it is paused, and a change counts from its day.
    /// </summary>
    Task<IReadOnlyList<RoutineOccurrence>> ListRoutineOccurrencesAsync(
        Guid familyId, DateOnly from, DateOnly to, CancellationToken cancellationToken);

    /// <summary>Returns the subset of <paramref name="taskIds"/> that exists in the family.</summary>
    Task<IReadOnlyCollection<Guid>> GetExistingTaskIdsAsync(
        Guid familyId, IReadOnlyCollection<Guid> taskIds, CancellationToken cancellationToken);
}
