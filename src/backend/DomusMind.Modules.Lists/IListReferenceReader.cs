namespace DomusMind.Modules.Lists;

/// <summary>Reads the records of other modules that a list can link to. Implemented by the host.</summary>
public interface IListReferenceReader
{
    Task<DateOnly?> FindMealPlanWeekStartAsync(Guid familyId, Guid mealPlanId, CancellationToken cancellationToken);
}

