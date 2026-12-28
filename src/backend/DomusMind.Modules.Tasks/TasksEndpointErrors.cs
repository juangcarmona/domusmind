using DomusMind.Modules.Tasks.Contracts;
using Microsoft.AspNetCore.Http;

namespace DomusMind.Modules.Tasks;

internal static class TasksEndpointErrors
{
    internal static IResult Result(TasksException error) => Results.Json(new { error = error.Message }, statusCode: error.Code switch
    {
        TasksErrorCode.TaskNotFound or TasksErrorCode.RoutineNotFound => 404,
        TasksErrorCode.AccessDenied => 403,
        TasksErrorCode.TaskAlreadyCompleted or TasksErrorCode.TaskAlreadyCancelled
            or TasksErrorCode.RoutineAlreadyPaused or TasksErrorCode.RoutineAlreadyActive => 409,
        TasksErrorCode.InvalidInput => 400,
        _ => 500,
    });
}
