using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Responsibilities.ValueObjects;
using DomusMind.Modules.Responsibilities;
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Modules.Responsibilities.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Responsibilities;

public sealed class CreateResponsibilityDomainCommandHandlerTests
{
    private static ResponsibilitiesDbContext CreateDb() => ResponsibilitiesTestSupport.CreateDb();

    private static CreateResponsibilityDomain.Handler BuildHandler(
        ResponsibilitiesDbContext? db = null,
        StubResponsibilitiesAuthorizationService? auth = null)
    {
        var context = db ?? CreateDb();
        return new CreateResponsibilityDomain.Handler(
            context,
            new SavingEventLogWriter(context),
            auth ?? new StubResponsibilitiesAuthorizationService(), new DomusMind.Application.Tests.Features.Tasks.StubHouseholdReader());
    }

    [Fact]
    public async Task Handle_WithValidInput_ReturnsResponse()
    {
        var familyId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var handler = BuildHandler();

        var result = await handler.Handle(
            new CreateResponsibilityDomain.Command("Finances", familyId, userId),
            CancellationToken.None);

        result.ResponsibilityDomainId.Should().NotBeEmpty();
        result.FamilyId.Should().Be(familyId);
        result.Name.Should().Be("Finances");
        result.CreatedAtUtc.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task Handle_PersistsDomainToDatabase()
    {
        var db = CreateDb();
        var handler = BuildHandler(db: db);
        var familyId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var result = await handler.Handle(
            new CreateResponsibilityDomain.Command("Health", familyId, userId),
            CancellationToken.None);

        var saved = await db.Areas
            .SingleOrDefaultAsync(d => d.Id == ResponsibilityDomainId.From(result.ResponsibilityDomainId));
        saved.Should().NotBeNull();
        saved!.Name.Value.Should().Be("Health");
        saved.FamilyId.Should().Be(FamilyId.From(familyId));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_EmptyName_ThrowsResponsibilitiesException(string name)
    {
        var handler = BuildHandler();

        var act = () => handler.Handle(
            new CreateResponsibilityDomain.Command(name, Guid.NewGuid(), Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<ResponsibilitiesException>()
            .Where(e => e.Code == ResponsibilitiesErrorCode.InvalidInput);
    }

    [Fact]
    public async Task Handle_AccessDenied_ThrowsResponsibilitiesException()
    {
        var auth = new StubResponsibilitiesAuthorizationService { CanAccess = false };
        var handler = BuildHandler(auth: auth);

        var act = () => handler.Handle(
            new CreateResponsibilityDomain.Command("Pets", Guid.NewGuid(), Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<ResponsibilitiesException>()
            .Where(e => e.Code == ResponsibilitiesErrorCode.AccessDenied);
    }
}
