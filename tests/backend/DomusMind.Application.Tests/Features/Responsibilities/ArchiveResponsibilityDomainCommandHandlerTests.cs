using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Responsibilities.Events;
using DomusMind.Domain.Responsibilities.ValueObjects;
using DomusMind.Domain.Shared;
using DomusMind.Modules.Responsibilities;
using DomusMind.Modules.Responsibilities.Contracts;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Responsibilities;

public sealed class ArchiveResponsibilityDomainCommandHandlerTests
{
    private static ResponsibilityDomain NewArea(FamilyId familyId)
    {
        var area = ResponsibilityDomain.Create(
            ResponsibilityDomainId.New(), familyId, ResponsibilityAreaName.Create("Home"),
            HexColor.From("#6A4C93"), DateTime.UtcNow);
        return area;
    }

    [Fact]
    public async Task Handle_ArchivesAreaAndPublishesTheArchivedEvent()
    {
        var db = ResponsibilitiesTestSupport.CreateDb();
        var area = NewArea(FamilyId.New());
        db.Areas.Add(area);
        await db.SaveChangesAsync();
        area.ClearDomainEvents();
        var writer = new SavingEventLogWriter(db);
        var handler = new ArchiveResponsibilityDomain.Handler(db, writer, new StubResponsibilitiesAuthorizationService(), new DomusMind.Application.Tests.Features.Tasks.StubHouseholdReader());

        var result = await handler.Handle(
            new ArchiveResponsibilityDomain.Command(area.Id.Value, Guid.NewGuid()), CancellationToken.None);

        result.ResponsibilityDomainId.Should().Be(area.Id.Value);
        (await db.Areas.SingleAsync(d => d.Id == area.Id)).IsArchived.Should().BeTrue();
        writer.WrittenEvents.Should().ContainSingle().Which.Should().BeOfType<ResponsibilityDomainArchived>()
            .Which.ResponsibilityDomainId.Should().Be(area.Id.Value);
    }

    [Fact]
    public async Task Handle_AlreadyArchived_ThrowsAlreadyArchived()
    {
        var db = ResponsibilitiesTestSupport.CreateDb();
        var area = NewArea(FamilyId.New());
        area.Archive();
        db.Areas.Add(area);
        await db.SaveChangesAsync();
        var handler = new ArchiveResponsibilityDomain.Handler(
            db, new SavingEventLogWriter(db), new StubResponsibilitiesAuthorizationService(), new DomusMind.Application.Tests.Features.Tasks.StubHouseholdReader());

        var act = () => handler.Handle(
            new ArchiveResponsibilityDomain.Command(area.Id.Value, Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<ResponsibilitiesException>()
            .Where(e => e.Code == ResponsibilitiesErrorCode.AlreadyArchived);
    }

    [Fact]
    public async Task Handle_AccessDenied_DoesNotChangeTheArea()
    {
        var db = ResponsibilitiesTestSupport.CreateDb();
        var area = NewArea(FamilyId.New());
        db.Areas.Add(area);
        await db.SaveChangesAsync();
        area.ClearDomainEvents();
        var writer = new SavingEventLogWriter(db);
        var handler = new ArchiveResponsibilityDomain.Handler(
            db, writer, new StubResponsibilitiesAuthorizationService { CanAccess = false }, new DomusMind.Application.Tests.Features.Tasks.StubHouseholdReader());

        var act = () => handler.Handle(
            new ArchiveResponsibilityDomain.Command(area.Id.Value, Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<ResponsibilitiesException>()
            .Where(e => e.Code == ResponsibilitiesErrorCode.AccessDenied);
        (await db.Areas.SingleAsync(d => d.Id == area.Id)).IsArchived.Should().BeFalse();
        writer.WrittenEvents.Should().BeEmpty();
    }
}
