using DomusMind.Domain.Family;
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Modules.Tasks.Contracts;

namespace DomusMind.Modules.Tasks;

internal static class HouseholdAreas
{
    /// <summary>Refuses an Area that is not an active one of the household of the task or routine.</summary>
    internal static async Task RequireActiveAsync(this IResponsibilityAreaReader areas, FamilyId family, Guid? area,
        CancellationToken cancellationToken)
    {
        if (area is { } id && (await areas.GetActiveAsync(family.Value, [id], 1, cancellationToken)).Count == 0)
            throw new TasksException(TasksErrorCode.InvalidInput, "The Area is not an active one of this household.");
    }
}
