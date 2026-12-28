using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Tasks.Contracts;

namespace DomusMind.Modules.Tasks.Persistence;

internal sealed class TaskCreator(ICommandDispatcher commands) : ITaskCreator
{
    public async Task<Guid> CreateAsync(Guid familyId, Guid requestedByUserId, string title, string? description,
        string? dueDate, CancellationToken cancellationToken)
    {
        var result = await commands.Dispatch(new CreateTask.CreateTaskCommand(
            title, familyId, description, dueDate, null, null, null, requestedByUserId), cancellationToken);
        return result.TaskId;
    }
}
