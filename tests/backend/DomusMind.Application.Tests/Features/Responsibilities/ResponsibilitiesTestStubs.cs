using System.Runtime.CompilerServices;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Abstractions;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Responsibilities;
using DomusMind.Modules.Responsibilities.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Responsibilities;

internal sealed class StubResponsibilitiesAuthorizationService : IFamilyAuthorizationService
{
    public bool CanAccess { get; set; } = true;

    public Task<bool> CanAccessFamilyAsync(Guid userId, Guid familyId, CancellationToken cancellationToken = default)
        => Task.FromResult(CanAccess);
}

/// <summary>Saves the module context like the commit participant does, and records the written events.</summary>
internal sealed class SavingEventLogWriter(ResponsibilitiesDbContext db) : IEventLogWriter
{
    public List<IDomainEvent> WrittenEvents { get; } = [];

    public async Task WriteAsync(IReadOnlyCollection<IAggregateRoot> aggregates, CancellationToken cancellationToken = default)
    {
        WrittenEvents.AddRange(aggregates.SelectMany(aggregate => aggregate.DomainEvents));
        await db.SaveChangesAsync(cancellationToken);
    }
}

/// <summary>Household members as Family would return them; one instance per test context.</summary>
internal sealed class FakeHouseholdMembers : IHouseholdMemberReader
{
    private readonly Dictionary<Guid, List<HouseholdMember>> _families = [];

    public void Add(Domain.Family.Family family) => _families[family.Id.Value] =
        family.Members.Select(m => new HouseholdMember(m.Id.Value, m.Name.Value)).ToList();

    public void AddRange(params Domain.Family.Family[] families)
    {
        foreach (var family in families) Add(family);
    }

    public Task<IReadOnlyList<HouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<HouseholdMember>?>(_families.GetValueOrDefault(familyId));
}

internal static class ResponsibilitiesTestSupport
{
    private static readonly ConditionalWeakTable<ResponsibilitiesDbContext, FakeHouseholdMembers> Members = new();

    public static ResponsibilitiesDbContext CreateDb() => new(new DbContextOptionsBuilder<ResponsibilitiesDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static readonly ConditionalWeakTable<DomusMindDbContext, ResponsibilitiesDbContext> Modules = new();

    /// <summary>The Responsibilities context that stands next to a core context in one test.</summary>
    public static ResponsibilitiesDbContext Areas(this DomusMindDbContext core) =>
        Modules.GetValue(core, _ => CreateDb());

    public static FakeHouseholdMembers Families(this ResponsibilitiesDbContext db) => Members.GetOrCreateValue(db);
}
