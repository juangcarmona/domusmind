using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Family;
using DomusMind.Domain.Shared;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.ValueObjects;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Modules.Tasks.Persistence;

namespace DomusMind.Application.Tests.Features.Tasks;

internal sealed class StubTasksAuthorizationService : IFamilyAuthorizationService
{
    public bool CanAccess { get; set; } = true;

    public Task<bool> CanAccessFamilyAsync(
        Guid userId, Guid familyId, CancellationToken cancellationToken = default)
        => Task.FromResult(CanAccess);
}

/// <summary>A household to which every person belongs. The API tests check the people who do not.</summary>
internal sealed class StubHouseholdReader : IHouseholdReader
{
    public Task<bool> HasMemberAsync(Guid familyId, Guid memberId, CancellationToken cancellationToken) => Task.FromResult(true);

    public Task<IReadOnlyList<HouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<HouseholdMember?> FindMemberAsync(Guid familyId, Guid memberId, CancellationToken cancellationToken) =>
        Task.FromResult<HouseholdMember?>(new(memberId, "Person", "Person", null, "Adult", false));
    public Task<HouseholdMember?> FindMemberAsync(Guid memberId, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<HouseholdMember?> FindMemberByAccountAsync(Guid familyId, Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<HouseholdMember?>(new(userId, "Person", "Person", userId, "Adult", false));
    public Task<HouseholdMember?> FindMemberByAccountAsync(Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<HouseholdSettings?> GetSettingsAsync(Guid familyId, CancellationToken cancellationToken) => Task.FromResult<HouseholdSettings?>(null);
}

/// <summary>A household in which every Area is active. The API tests check the ones that are not.</summary>
internal sealed class StubAreaReader : IResponsibilityAreaReader
{
    public Task<IReadOnlyList<ActiveArea>> GetActiveAsync(Guid familyId, IReadOnlyCollection<Guid>? areaIds, int limit, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ActiveArea>>([.. (areaIds ?? []).Select(id => new ActiveArea(id, "Area", null))]);

    public Task<bool> ExistsAsync(Guid familyId, Guid areaId, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<IReadOnlyDictionary<Guid, string>> GetNamesAsync(Guid familyId, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<IReadOnlyList<MemberAreaAssignment>> GetAssignmentsAsync(Guid familyId, Guid memberId, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<IReadOnlyCollection<Guid>> GetExistingIdsAsync(Guid familyId, IReadOnlyCollection<Guid> areaIds, CancellationToken cancellationToken) => throw new NotSupportedException();
}

internal sealed record TaskLogEntry(string EventType);

/// <summary>Event log stand-in: saves the Tasks context and records the persisted event types.</summary>
internal sealed class TasksEventLogWriter(TasksDbContext db) : IEventLogWriter
{
    public async Task WriteAsync(
        IReadOnlyCollection<IAggregateRoot> aggregates,
        CancellationToken cancellationToken = default)
    {
        await db.SaveChangesAsync(cancellationToken);
        db.EventLog().AddRange(aggregates.SelectMany(aggregate => aggregate.DomainEvents)
            .Select(domainEvent => new TaskLogEntry(domainEvent.GetType().Name)));
    }
}

internal static class TasksTestLog
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TasksDbContext, List<TaskLogEntry>> Logs = new();

    public static List<TaskLogEntry> EventLog(this TasksDbContext db) => Logs.GetOrCreateValue(db);
}

/// <summary>Helpers for building HouseholdTask domain objects in tests.</summary>
internal static class TaskTestHelpers
{
    public static HouseholdTask MakeTask(
        FamilyId familyId,
        string title,
        DateOnly? dueDate = null,
        TimeOnly? dueTime = null)
    {
        TaskSchedule schedule = (dueDate, dueTime) switch
        {
            (null, _) => TaskSchedule.NoSchedule(),
            (not null, null) => TaskSchedule.WithDueDate(dueDate.Value),
            (not null, not null) => TaskSchedule.WithDueDateTime(dueDate.Value, dueTime.Value),
        };
        return HouseholdTask.Create(
            TaskId.New(), familyId,
            TaskTitle.Create(title), null,
            schedule,
            HexColor.From("#3B82F6"),
            DateTime.UtcNow);
    }
}
