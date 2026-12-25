using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;

namespace DomusMind.Application.Tests.Features.Lists;

internal sealed class StubListAuthorizationService : IFamilyAuthorizationService
{
    public bool CanAccess { get; set; } = true;

    public Task<bool> CanAccessFamilyAsync(
        Guid userId, Guid familyId, CancellationToken cancellationToken = default)
        => Task.FromResult(CanAccess);
}

internal sealed class StubListEventLogWriter : IEventLogWriter
{
    public List<IDomainEvent> WrittenEvents { get; } = [];

    public Task WriteAsync(
        IReadOnlyCollection<IAggregateRoot> aggregates, CancellationToken cancellationToken = default)
    {
        WrittenEvents.AddRange(aggregates.SelectMany(aggregate => aggregate.DomainEvents));
        return Task.CompletedTask;
    }
}

internal sealed class StubListReferenceReader : DomusMind.Modules.Lists.IListReferenceReader
{
    public Dictionary<Guid, DateOnly> MealPlanWeeks { get; } = [];

    public Task<DateOnly?> FindMealPlanWeekStartAsync(Guid familyId, Guid mealPlanId,
        CancellationToken cancellationToken)
        => Task.FromResult<DateOnly?>(MealPlanWeeks.TryGetValue(mealPlanId, out var week) ? week : null);
}

/// <summary>Knows the Plans a test registers; the Lists module reads Plans only through the Calendar port.</summary>
internal sealed class StubCalendarPlanReader : DomusMind.Modules.Calendar.Contracts.ICalendarPlanReader
{
    private readonly Dictionary<Guid, DomusMind.Modules.Calendar.Contracts.CalendarPlanRecord> _plans = [];

    public void Add(Guid familyId, Guid planId, string title) => _plans[planId] = new(
        planId, familyId, title, null, "Scheduled", "#3B82F6", null, DateOnly.FromDateTime(DateTime.UtcNow), null, null,
        null, [], [], DateTime.UtcNow);

    public Task<DomusMind.Modules.Calendar.Contracts.CalendarPlanRecord?> FindAnyAsync(Guid planId, CancellationToken cancellationToken) =>
        Task.FromResult(_plans.GetValueOrDefault(planId));

    public Task<DomusMind.Modules.Calendar.Contracts.CalendarPlanRecord?> FindAsync(Guid familyId, Guid planId, CancellationToken cancellationToken) =>
        Task.FromResult(_plans.GetValueOrDefault(planId) is { } plan && plan.FamilyId == familyId ? plan : null);

    public Task<IReadOnlyList<DomusMind.Modules.Calendar.Contracts.CalendarPlanRecord>> GetPlansAsync(Guid familyId, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<IReadOnlyList<DomusMind.Modules.Calendar.Contracts.CalendarPlanRecord>> GetActivePlansOverlappingAsync(Guid familyId, DateOnly start, DateOnly endExclusive, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<bool> IsActiveAsync(Guid familyId, Guid planId, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<IReadOnlyList<DomusMind.Modules.Calendar.Contracts.CalendarPlanRecord>> GetScheduledAsync(Guid familyId, IReadOnlyCollection<Guid>? onlyIds, DateOnly from, DateOnly to, int take, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<IReadOnlyList<DomusMind.Modules.Calendar.Contracts.CalendarPlanOption>> GetScheduledOptionsAsync(Guid familyId, int take, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<IReadOnlyCollection<Guid>> GetExistingIdsAsync(Guid familyId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<bool> HasContainingPlanAsync(Guid familyId, Guid memberId, DateOnly date, TimeOnly time, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<IReadOnlyList<DomusMind.Modules.Calendar.Contracts.CalendarTimelineNoteRecord>> GetNotesAsync(Guid familyId, DateOnly day, int take, CancellationToken cancellationToken) => throw new NotSupportedException();
}

internal static class ListTestHelpers
{
    public static SharedList MakeList(
        FamilyId familyId,
        string name = "Test List",
        string kind = "Shopping",
        DateTime? createdAtUtc = null)
        => SharedList.Create(
            ListId.New(),
            familyId,
            ListName.Create(name),
            ListKind.Create(kind),
            areaId: null,
            linkedEntityType: null,
            linkedEntityId: null,
            createdAtUtc: createdAtUtc ?? DateTime.UtcNow);
}
