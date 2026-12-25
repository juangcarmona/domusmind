namespace DomusMind.Modules.Lists;

/// <summary>Reads the records of other modules that a list can link to. Implemented by the host.</summary>
public interface IListReferenceReader
{
    Task<ListCalendarEventReference?> FindCalendarEventAsync(Guid eventId, CancellationToken cancellationToken);

    Task<DateOnly?> FindMealPlanWeekStartAsync(Guid familyId, Guid mealPlanId, CancellationToken cancellationToken);
}

public sealed record ListCalendarEventReference(Guid FamilyId, string Title);
