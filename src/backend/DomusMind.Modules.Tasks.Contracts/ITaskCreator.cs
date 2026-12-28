namespace DomusMind.Modules.Tasks.Contracts;

/// <summary>Creates a household task on behalf of another module; throws <see cref="TasksException"/> on refusal.</summary>
public interface ITaskCreator
{
    Task<Guid> CreateAsync(
        Guid familyId,
        Guid requestedByUserId,
        string title,
        string? description,
        string? dueDate,
        CancellationToken cancellationToken);
}
