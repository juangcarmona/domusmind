using DomusMind.Modules.Tasks.Contracts;
using DomusMind.Modules.Responsibilities.Contracts;
using static DomusMind.Modules.Family.UpdateMember;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Modules.Family.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Family;

public sealed class UpdateMemberCommandHandlerTests
{
    private static FamilyDbContext CreateDb()
        => new(new DbContextOptionsBuilder<FamilyDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static UpdateMemberCommandHandler BuildHandler(
        FamilyDbContext db,
        StubFamilyAuthorizationService? auth = null, PetRestrictionTasks? tasks = null, PetRestrictionAreas? areas = null)
        => new(db, new StubFamilyMutationLock(), new FamilyEventLogWriter(db), auth ?? new StubFamilyAuthorizationService(),
            new DomusMind.Application.Tests.Features.Auth.InMemoryAuthUserRepository(), tasks ?? new(), areas ?? new());

    private static async Task<(FamilyDbContext Db, Domain.Family.Family Family, Guid ManagerUserId, MemberId TargetMemberId)> BuildFamilyWithManagerAndMemberAsync()
    {
        var db = CreateDb();
        var managerUserId = Guid.NewGuid();

        var family = Domain.Family.Family.Create(
            FamilyId.New(),
            FamilyName.Create("Test Family"),
            null,
            DateTime.UtcNow);

        family.AddMember(
            MemberId.New(),
            MemberName.Create("Manager"),
            MemberRole.Adult,
            isManager: true,
            birthDate: null,
            DateTime.UtcNow,
            authUserId: managerUserId);

        var targetMemberId = MemberId.New();
        family.AddMember(
            targetMemberId,
            MemberName.Create("Alice"),
            MemberRole.Adult,
            isManager: false,
            birthDate: null,
            DateTime.UtcNow);

        db.Set<Domain.Family.Family>().Add(family);
        await db.SaveChangesAsync();
        family.ClearDomainEvents();
        return (db, family, managerUserId, targetMemberId);
    }

    [Theory]
    [InlineData("task")]
    [InlineData("area")]
    public async Task Handle_PersonWithAssignments_CannotBecomePet(string assignment)
    {
        var (db, family, manager, target) = await BuildFamilyWithManagerAndMemberAsync();
        var tasks = new PetRestrictionTasks();
        var areas = new PetRestrictionAreas();
        if (assignment == "task") tasks.Items = [new TaskItem(Guid.NewGuid(), family.Id.Value, "Task", null, null, "Completed", "#112233", null, target.Value)];
        else areas.Assignments = [new MemberAreaAssignment(Guid.NewGuid(), "Area", "PrimaryOwner")];
        var act = () => BuildHandler(db, tasks: tasks, areas: areas).Handle(new UpdateMemberCommand(
            family.Id.Value, target.Value, "Pet", "Pet", null, false, manager), CancellationToken.None);
        await act.Should().ThrowAsync<FamilyException>()
            .Where(e => e.Code == FamilyErrorCode.PetConversionRestricted && e.Message.Contains("access, assigned tasks or areas"));
        family.Members.Single(m => m.Id == target).Role.Should().Be(MemberRole.Adult);
    }

    [Fact]
    public async Task Handle_PersonWithoutAccessOrAssignments_CanBecomePet()
    {
        var (db, family, manager, target) = await BuildFamilyWithManagerAndMemberAsync();
        var result = await BuildHandler(db).Handle(new UpdateMemberCommand(
            family.Id.Value, target.Value, "Pet", "Pet", null, false, manager), CancellationToken.None);
        result.Role.Should().Be("Pet");
    }

    // BR-FAMILY-PET-RESTRICTIONS
    [Fact]
    public async Task Handle_PersonWithAccess_CannotBecomePet()
    {
        var (db, family, manager, target) = await BuildFamilyWithManagerAndMemberAsync();
        family.Members.Single(m => m.Id == target).LinkAccount(Guid.NewGuid());
        await db.SaveChangesAsync();
        var act = () => BuildHandler(db).Handle(new UpdateMemberCommand(
            family.Id.Value, target.Value, "Pet", "Pet", null, false, manager), CancellationToken.None);
        await act.Should().ThrowAsync<FamilyException>()
            .Where(e => e.Code == FamilyErrorCode.PetConversionRestricted && e.Message.Contains("access, assigned tasks or areas"));
        family.Members.Single(m => m.Id == target).Role.Should().Be(MemberRole.Adult);
    }

    [Fact]
    public async Task Handle_WithValidInput_UpdatesMemberDetails()
    {
        var (db, family, managerUserId, targetMemberId) = await BuildFamilyWithManagerAndMemberAsync();
        var handler = BuildHandler(db);

        var birthDate = new DateOnly(1990, 3, 20);
        var result = await handler.Handle(
            new UpdateMemberCommand(
                family.Id.Value,
                targetMemberId.Value,
                "Alice Updated",
                "Adult",
                birthDate,
                false,
                managerUserId),
            CancellationToken.None);

        result.MemberId.Should().Be(targetMemberId.Value);
        result.Name.Should().Be("Alice Updated");
        result.BirthDate.Should().Be(birthDate);
        result.IsManager.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_PersistsChangesToDatabase()
    {
        var (db, family, managerUserId, targetMemberId) = await BuildFamilyWithManagerAndMemberAsync();
        var handler = BuildHandler(db);

        await handler.Handle(
            new UpdateMemberCommand(
                family.Id.Value,
                targetMemberId.Value,
                "Bob",
                "Child",
                null,
                false,
                managerUserId),
            CancellationToken.None);

        var saved = await db.Set<FamilyMember>().FindAsync(targetMemberId);
        saved.Should().NotBeNull();
        saved!.Name.Value.Should().Be("Bob");
        saved.Role.Value.Should().Be("Child");
    }

    [Fact]
    public async Task Handle_AccessDenied_ThrowsFamilyException()
    {
        var (db, family, _, targetMemberId) = await BuildFamilyWithManagerAndMemberAsync();
        var auth = new StubFamilyAuthorizationService { CanAccess = false };
        var handler = BuildHandler(db, auth);

        var act = () => handler.Handle(
            new UpdateMemberCommand(
                family.Id.Value,
                targetMemberId.Value,
                "Alice",
                "Adult",
                null,
                false,
                Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<FamilyException>()
            .Where(e => e.Code == FamilyErrorCode.AccessDenied);
    }

    [Fact]
    public async Task Handle_NonManagerUser_ThrowsFamilyException()
    {
        var db = CreateDb();
        var nonManagerUserId = Guid.NewGuid();

        var family = Domain.Family.Family.Create(
            FamilyId.New(),
            FamilyName.Create("Test Family"),
            null,
            DateTime.UtcNow);

        family.AddMember(
            MemberId.New(),
            MemberName.Create("Regular"),
            MemberRole.Adult,
            isManager: false,
            birthDate: null,
            DateTime.UtcNow,
            authUserId: nonManagerUserId);

        var targetMemberId = MemberId.New();
        family.AddMember(
            targetMemberId,
            MemberName.Create("Target"),
            MemberRole.Adult,
            isManager: false,
            birthDate: null,
            DateTime.UtcNow);

        db.Set<Domain.Family.Family>().Add(family);
        await db.SaveChangesAsync();
        family.ClearDomainEvents();

        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new UpdateMemberCommand(
                family.Id.Value,
                targetMemberId.Value,
                "Target Updated",
                "Adult",
                null,
                false,
                nonManagerUserId),
            CancellationToken.None);

        await act.Should().ThrowAsync<FamilyException>()
            .Where(e => e.Code == FamilyErrorCode.AccessDenied);
    }

    [Fact]
    public async Task Handle_FamilyNotFound_ThrowsFamilyException()
    {
        var db = CreateDb();
        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new UpdateMemberCommand(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "Alice",
                "Adult",
                null,
                false,
                Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<FamilyException>()
            .Where(e => e.Code == FamilyErrorCode.FamilyNotFound);
    }

    [Fact]
    public async Task Handle_MemberNotFound_ThrowsFamilyException()
    {
        var (db, family, managerUserId, _) = await BuildFamilyWithManagerAndMemberAsync();
        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new UpdateMemberCommand(
                family.Id.Value,
                Guid.NewGuid(), // non-existing member
                "Alice",
                "Adult",
                null,
                false,
                managerUserId),
            CancellationToken.None);

        await act.Should().ThrowAsync<FamilyException>()
            .Where(e => e.Code == FamilyErrorCode.MemberNotFound);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_EmptyMemberName_ThrowsFamilyException(string name)
    {
        var (db, family, managerUserId, targetMemberId) = await BuildFamilyWithManagerAndMemberAsync();
        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new UpdateMemberCommand(
                family.Id.Value,
                targetMemberId.Value,
                name,
                "Adult",
                null,
                false,
                managerUserId),
            CancellationToken.None);

        await act.Should().ThrowAsync<FamilyException>()
            .Where(e => e.Code == FamilyErrorCode.InvalidInput);
    }

    [Fact]
    public async Task Handle_FutureBirthDate_ThrowsFamilyException()
    {
        var (db, family, managerUserId, targetMemberId) = await BuildFamilyWithManagerAndMemberAsync();
        var handler = BuildHandler(db);

        var futureBirthDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));

        var act = () => handler.Handle(
            new UpdateMemberCommand(
                family.Id.Value,
                targetMemberId.Value,
                "Alice",
                "Adult",
                futureBirthDate,
                false,
                managerUserId),
            CancellationToken.None);

        await act.Should().ThrowAsync<FamilyException>()
            .Where(e => e.Code == FamilyErrorCode.InvalidInput);
    }

    [Fact]
    public async Task Handle_ManagerFlagOnChildRole_ThrowsFamilyException()
    {
        var (db, family, managerUserId, targetMemberId) = await BuildFamilyWithManagerAndMemberAsync();
        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new UpdateMemberCommand(
                family.Id.Value,
                targetMemberId.Value,
                "Alice",
                "Child",
                null,
                true, // manager=true but role=Child is invalid
                managerUserId),
            CancellationToken.None);

        await act.Should().ThrowAsync<FamilyException>()
            .Where(e => e.Code == FamilyErrorCode.InvalidInput);
    }
}

internal sealed class PetRestrictionTasks : ITaskReader
{
    public IReadOnlyList<TaskItem> Items { get; set; } = [];
    public Task<IReadOnlyList<TaskItem>> ListAsync(Guid familyId, TaskListFilter filter, CancellationToken ct)
        => Task.FromResult<IReadOnlyList<TaskItem>>(Items.Where(x => x.FamilyId == familyId && x.AssigneeId == filter.AssigneeId).ToList());
    public Task<IReadOnlyList<RoutineItem>> ListRoutinesAsync(Guid familyId, CancellationToken ct) => Task.FromResult<IReadOnlyList<RoutineItem>>([]);
    public Task<IReadOnlyList<RoutineOccurrence>> ListRoutineOccurrencesAsync(Guid familyId, DateOnly from, DateOnly to, CancellationToken ct) => throw new NotSupportedException();
    public Task<IReadOnlyCollection<Guid>> GetExistingTaskIdsAsync(Guid familyId, IReadOnlyCollection<Guid> ids, CancellationToken ct) => throw new NotSupportedException();
}
internal sealed class PetRestrictionAreas : IResponsibilityAreaReader
{
    public IReadOnlyList<MemberAreaAssignment> Assignments { get; set; } = [];
    public Task<IReadOnlyList<MemberAreaAssignment>> GetAssignmentsAsync(Guid familyId, Guid memberId, CancellationToken ct) => Task.FromResult(Assignments);
    public Task<bool> ExistsAsync(Guid familyId, Guid areaId, CancellationToken ct) => throw new NotSupportedException();
    public Task<IReadOnlyDictionary<Guid, string>> GetNamesAsync(Guid familyId, CancellationToken ct) => throw new NotSupportedException();
    public Task<IReadOnlyList<ActiveArea>> GetActiveAsync(Guid familyId, IReadOnlyCollection<Guid>? ids, int limit, CancellationToken ct) => throw new NotSupportedException();
    public Task<IReadOnlyCollection<Guid>> GetExistingIdsAsync(Guid familyId, IReadOnlyCollection<Guid> ids, CancellationToken ct) => throw new NotSupportedException();
}
