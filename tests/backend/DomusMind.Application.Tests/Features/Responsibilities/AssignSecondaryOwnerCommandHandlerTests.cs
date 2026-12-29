using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Responsibilities.ValueObjects;
using DomusMind.Domain.Shared;
using DomusMind.Modules.Responsibilities;
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Modules.Responsibilities.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Responsibilities;

public sealed class AssignSecondaryOwnerCommandHandlerTests
{
    private static ResponsibilitiesDbContext CreateDb() => ResponsibilitiesTestSupport.CreateDb();

    private static AssignSecondaryOwner.Handler BuildHandler(
        ResponsibilitiesDbContext db,
        StubResponsibilitiesAuthorizationService? auth = null)
        => new(db, new SavingEventLogWriter(db), auth ?? new StubResponsibilitiesAuthorizationService(), new DomusMind.Application.Tests.Features.Tasks.StubHouseholdReader());

    private static async Task<(ResponsibilitiesDbContext Db, ResponsibilityDomain Domain)> BuildWithDomainAsync()
    {
        var db = CreateDb();
        var domain = ResponsibilityDomain.Create(
            ResponsibilityDomainId.New(),
            FamilyId.New(),
            ResponsibilityAreaName.Create("Health"),
            HexColor.From("#6A4C93"),
            DateTime.UtcNow);
        db.Areas.Add(domain);
        await db.SaveChangesAsync();
        domain.ClearDomainEvents();
        return (db, domain);
    }

    [Fact]
    public async Task Handle_WithValidInput_ReturnsResponse()
    {
        var (db, domain) = await BuildWithDomainAsync();
        var memberId = Guid.NewGuid();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new AssignSecondaryOwner.Command(domain.Id.Value, memberId, Guid.NewGuid()),
            CancellationToken.None);

        result.ResponsibilityDomainId.Should().Be(domain.Id.Value);
        result.MemberId.Should().Be(memberId);
    }

    [Fact]
    public async Task Handle_DomainNotFound_ThrowsResponsibilitiesException()
    {
        var db = CreateDb();
        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new AssignSecondaryOwner.Command(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<ResponsibilitiesException>()
            .Where(e => e.Code == ResponsibilitiesErrorCode.ResponsibilityDomainNotFound);
    }

    [Fact]
    public async Task Handle_AccessDenied_ThrowsResponsibilitiesException()
    {
        var (db, domain) = await BuildWithDomainAsync();
        var auth = new StubResponsibilitiesAuthorizationService { CanAccess = false };
        var handler = BuildHandler(db, auth);

        var act = () => handler.Handle(
            new AssignSecondaryOwner.Command(domain.Id.Value, Guid.NewGuid(), Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<ResponsibilitiesException>()
            .Where(e => e.Code == ResponsibilitiesErrorCode.AccessDenied);
    }

    [Fact]
    public async Task Handle_DuplicateSecondaryOwner_ThrowsResponsibilitiesException()
    {
        var (db, domain) = await BuildWithDomainAsync();
        var memberId = Guid.NewGuid();
        var handler = BuildHandler(db);

        // Assign the first time - should succeed
        await handler.Handle(
            new AssignSecondaryOwner.Command(domain.Id.Value, memberId, Guid.NewGuid()),
            CancellationToken.None);

        // Assign the same member again on a fresh load - should throw
        var act = () => handler.Handle(
            new AssignSecondaryOwner.Command(domain.Id.Value, memberId, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<ResponsibilitiesException>()
            .Where(e => e.Code == ResponsibilitiesErrorCode.DuplicateSecondaryOwner);
    }
}
