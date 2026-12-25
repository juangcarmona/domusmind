using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Responsibilities.ValueObjects;
using DomusMind.Domain.Shared;
using DomusMind.Modules.Responsibilities;
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Modules.Responsibilities.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Responsibilities;

public sealed class GetHouseholdAreasQueryHandlerTests
{
    private static ResponsibilitiesDbContext CreateDb() => ResponsibilitiesTestSupport.CreateDb();

    private static GetHouseholdAreas.Handler BuildHandler(
        ResponsibilitiesDbContext db,
        StubResponsibilitiesAuthorizationService? auth = null)
        => new(db, db.Families(), auth ?? new StubResponsibilitiesAuthorizationService());

    private static Domain.Family.Family MakeFamily(FamilyId familyId, MemberId memberId, string name = "Alice")
    {
        var family = Domain.Family.Family.Create(familyId, FamilyName.Create("Test"), null, DateTime.UtcNow);
        family.AddMember(memberId, MemberName.Create(name), MemberRole.Create("Adult"), DateTime.UtcNow);
        family.ClearDomainEvents();
        return family;
    }

    private static ResponsibilityDomain MakeDomain(FamilyId familyId, string name, MemberId? owner = null)
    {
        var d = ResponsibilityDomain.Create(
            ResponsibilityDomainId.New(), familyId,
            ResponsibilityAreaName.Create(name), HexColor.From("#6A4C93"), DateTime.UtcNow);
        if (owner.HasValue) d.AssignPrimaryOwner(owner.Value);
        d.ClearDomainEvents();
        return d;
    }

    [Fact]
    public async Task Handle_AccessDenied_ThrowsResponsibilitiesException()
    {
        var db = CreateDb();
        var auth = new StubResponsibilitiesAuthorizationService { CanAccess = false };
        var handler = BuildHandler(db, auth);

        var act = () => handler.Handle(
            new GetHouseholdAreas.Query(Guid.NewGuid(), Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<ResponsibilitiesException>()
            .Where(e => e.Code == ResponsibilitiesErrorCode.AccessDenied);
    }

    [Fact]
    public async Task Handle_ReturnsAllAreasForFamily()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var member = MemberId.New();

        db.Families().Add(MakeFamily(familyId, member));
        db.Areas.AddRange(
            MakeDomain(familyId, "Finance"),
            MakeDomain(familyId, "Maintenance"));
        await db.SaveChangesAsync();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new GetHouseholdAreas.Query(familyId.Value, Guid.NewGuid()),
            CancellationToken.None);

        result.Areas.Should().HaveCount(2);
    }

    [Fact]
    public async Task Handle_ArchivedFilterReturnsOnlyArchivedAreas()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        db.Families().Add(MakeFamily(familyId, MemberId.New()));
        var active = MakeDomain(familyId, "Active");
        var archived = MakeDomain(familyId, "Archived");
        archived.Archive();
        db.Areas.AddRange(active, archived);
        await db.SaveChangesAsync();
        var handler = BuildHandler(db);

        var activeResult = await handler.Handle(
            new GetHouseholdAreas.Query(familyId.Value, Guid.NewGuid()), CancellationToken.None);
        var archivedResult = await handler.Handle(
            new GetHouseholdAreas.Query(familyId.Value, Guid.NewGuid(), ArchivedOnly: true), CancellationToken.None);

        activeResult.Areas.Should().ContainSingle().Which.Name.Should().Be("Active");
        archivedResult.Areas.Should().ContainSingle().Which.Name.Should().Be("Archived");
        archivedResult.Areas.Single().IsArchived.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_AreaWithPrimaryOwner_IncludesOwnerName()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var member = MemberId.New();

        db.Families().Add(MakeFamily(familyId, member, "Alice"));
        db.Areas.Add(MakeDomain(familyId, "Finance", member));
        await db.SaveChangesAsync();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new GetHouseholdAreas.Query(familyId.Value, Guid.NewGuid()),
            CancellationToken.None);

        var area = result.Areas.Single();
        area.PrimaryOwnerId.Should().Be(member.Value);
        area.PrimaryOwnerName.Should().Be("Alice");
    }

    [Fact]
    public async Task Handle_AreaWithNoOwner_HasNullOwner()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var member = MemberId.New();

        db.Families().Add(MakeFamily(familyId, member));
        db.Areas.Add(MakeDomain(familyId, "Chores"));
        await db.SaveChangesAsync();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new GetHouseholdAreas.Query(familyId.Value, Guid.NewGuid()),
            CancellationToken.None);

        var area = result.Areas.Single();
        area.PrimaryOwnerId.Should().BeNull();
        area.PrimaryOwnerName.Should().BeNull();
    }

    [Fact]
    public async Task Handle_ExcludesOtherFamilyAreas()
    {
        var db = CreateDb();
        var familyA = FamilyId.New();
        var familyB = FamilyId.New();
        var memberA = MemberId.New();
        var memberB = MemberId.New();

        db.Families().AddRange(
            MakeFamily(familyA, memberA),
            MakeFamily(familyB, memberB));
        db.Areas.AddRange(
            MakeDomain(familyA, "Finance"),
            MakeDomain(familyB, "Maintenance"));
        await db.SaveChangesAsync();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new GetHouseholdAreas.Query(familyA.Value, Guid.NewGuid()),
            CancellationToken.None);

        result.Areas.Should().ContainSingle()
            .Which.Name.Should().Be("Finance");
    }
}
