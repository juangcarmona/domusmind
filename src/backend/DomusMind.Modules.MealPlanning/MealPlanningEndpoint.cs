using DomusMind.Application.Abstractions.Security;
using Microsoft.AspNetCore.Http;

namespace DomusMind.Modules.MealPlanning;

/// <summary>Shared HTTP behaviour of the Meal Planning endpoints: sign-in check and the existing error mapping.</summary>
internal static class MealPlanningEndpoint
{
    internal static async Task<IResult> Execute(ICurrentUser currentUser, Func<Guid, Task<IResult>> action,
        bool invalidOperationIsBadRequest = true)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not { } userId) return Results.Unauthorized();
        try
        {
            return await action(userId);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Results.Json(new { error = ex.Message }, statusCode: StatusCodes.Status403Forbidden);
        }
        catch (InvalidOperationException ex) when (invalidOperationIsBadRequest)
        {
            return Results.Json(new { error = ex.Message }, statusCode: StatusCodes.Status400BadRequest);
        }
    }
}
