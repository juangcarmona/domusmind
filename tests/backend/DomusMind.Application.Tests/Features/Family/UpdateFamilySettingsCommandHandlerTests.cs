using static DomusMind.Modules.Family.UpdateFamilySettings;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Modules.Family.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Family;

public sealed class UpdateFamilySettingsCommandHandlerTests
{
    private static readonly Guid ManagerUserId = Guid.NewGuid();

    private static FamilyDbContext CreateDb()
        => new(new DbContextOptionsBuilder<FamilyDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static async Task<(FamilyDbContext Db, Domain.Family.Family Family)> BuildWithFamilyAsync(
        string name = "Test Family",
        string? languageCode = null)
    {
        var db = CreateDb();
        var family = Domain.Family.Family.Create(
            FamilyId.New(),
            FamilyName.Create(name),
            languageCode,
            DateTime.UtcNow);
        family.AddMember(MemberId.New(), MemberName.Create("Manager"), MemberRole.Create("Adult"), true, null, DateTime.UtcNow, ManagerUserId);
        family.ClearDomainEvents();
        db.Set<Domain.Family.Family>().Add(family);
        await db.SaveChangesAsync();
        return (db, family);
    }

    private static UpdateFamilySettingsCommandHandler BuildHandler(
        FamilyDbContext db,
        StubFamilyAuthorizationService? auth = null,
        StubSupportedLanguageReader? languages = null)
        => new(db, new FamilyEventLogWriter(db), auth ?? new StubFamilyAuthorizationService(), languages ?? new StubSupportedLanguageReader());

    [Fact]
    public async Task Handle_UpdatesNameAndPersists()
    {
        var (db, family) = await BuildWithFamilyAsync("Old Name");
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new UpdateFamilySettingsCommand(family.Id.Value, ManagerUserId, "New Name", null, null, null),
            CancellationToken.None);

        result.Name.Should().Be("New Name");
        var persisted = await db.Set<Domain.Family.Family>().SingleAsync(f => f.Id == family.Id);
        persisted.Name.Value.Should().Be("New Name");
    }

    [Fact]
    public async Task Handle_PersistsIcon_PreservesItForOlderClients_AndCanResetIt()
    {
        const string icon = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGPwMOj5DwADzAIE00AHpgAAAABJRU5ErkJggg==";
        var (db, family) = await BuildWithFamilyAsync();
        var handler = BuildHandler(db);
        var command = new UpdateFamilySettingsCommand(family.Id.Value, ManagerUserId, "Family", null, null, null);

        (await handler.Handle(command with { IconPng = icon }, CancellationToken.None)).IconPng.Should().Be(icon);
        db.ChangeTracker.Clear();
        (await handler.Handle(command, CancellationToken.None)).IconPng.Should().Be(icon);
        (await handler.Handle(command with { IconPng = "" }, CancellationToken.None)).IconPng.Should().BeNull();
    }

    [Fact]
    public async Task Handle_RejectsAnInvalidIconWithoutRenamingTheFamily()
    {
        var (db, family) = await BuildWithFamilyAsync();
        var handler = BuildHandler(db);
        var update = () => handler.Handle(new UpdateFamilySettingsCommand(
            family.Id.Value, ManagerUserId, "Replacement", null, null, null, IconPng: "PHN2Zz4="), CancellationToken.None);
        await update.Should().ThrowAsync<FamilyException>().Where(e => e.Code == FamilyErrorCode.InvalidInput);
        family.Name.Value.Should().Be("Test Family");
    }

    [Fact]
    public async Task Handle_UpdatesLanguageCode()
    {
        var (db, family) = await BuildWithFamilyAsync();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new UpdateFamilySettingsCommand(family.Id.Value, ManagerUserId, "Test Family", "es", null, null),
            CancellationToken.None);

        result.PrimaryLanguageCode.Should().Be("es");
    }

    [Fact]
    public async Task Handle_UpdatesFirstDayOfWeek()
    {
        var (db, family) = await BuildWithFamilyAsync();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new UpdateFamilySettingsCommand(family.Id.Value, ManagerUserId, "Test Family", null, "monday", null),
            CancellationToken.None);

        result.FirstDayOfWeek.Should().Be("monday");
    }

    [Fact]
    public async Task Handle_UpdatesDateFormatPreference()
    {
        var (db, family) = await BuildWithFamilyAsync();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new UpdateFamilySettingsCommand(family.Id.Value, ManagerUserId, "Test Family", null, null, "dd/MM/yyyy"),
            CancellationToken.None);

        result.DateFormatPreference.Should().Be("dd/MM/yyyy");
    }

    [Fact]
    public async Task Handle_ClearsOptionalFields_WhenNullProvided()
    {
        var (db, family) = await BuildWithFamilyAsync("Family", "en");
        var handler = BuildHandler(db);

        // First set some values
        await handler.Handle(
            new UpdateFamilySettingsCommand(family.Id.Value, ManagerUserId, "Family", "es", "monday", "dd/MM/yyyy"),
            CancellationToken.None);

        // Then clear them
        var result = await handler.Handle(
            new UpdateFamilySettingsCommand(family.Id.Value, ManagerUserId, "Family", null, null, null),
            CancellationToken.None);

        result.PrimaryLanguageCode.Should().BeNull();
        result.FirstDayOfWeek.Should().BeNull();
        result.DateFormatPreference.Should().BeNull();
    }

    [Theory]
    [InlineData("Europe/Madrid")]
    [InlineData("America/New_York")]
    public async Task Handle_ManagerPersistsOfficialIanaZone_AndOlderClientsPreserveIt(string zone)
    {
        var (db, family) = await BuildWithFamilyAsync();
        var handler = BuildHandler(db);
        var result = await handler.Handle(new UpdateFamilySettingsCommand(
            family.Id.Value, ManagerUserId, "Family", null, null, null, zone), CancellationToken.None);
        result.TimeZoneId.Should().Be(zone);
        db.ChangeTracker.Clear();
        (await db.Set<Domain.Family.Family>().SingleAsync()).TimeZoneId.Should().Be(zone);
        var olderClient = await handler.Handle(new UpdateFamilySettingsCommand(
            family.Id.Value, ManagerUserId, "Renamed", null, null, null), CancellationToken.None);
        olderClient.TimeZoneId.Should().Be(zone);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Local/Unknown")]
    [InlineData("Romance Standard Time")]
    public async Task Handle_RejectsMissingInvalidOrNonIanaZone(string zone)
    {
        var (db, family) = await BuildWithFamilyAsync();
        var handler = BuildHandler(db);
        var act = () => handler.Handle(new UpdateFamilySettingsCommand(
            family.Id.Value, ManagerUserId, "Family", null, null, null, zone), CancellationToken.None);
        await act.Should().ThrowAsync<FamilyException>().Where(e => e.Code == FamilyErrorCode.InvalidInput);
        family.TimeZoneId.Should().BeNull();
    }

    [Theory]
    [InlineData("Adult")]
    [InlineData("Child")]
    public async Task Handle_NonManagersCannotEstablishHouseholdAuthority(string role)
    {
        var (db, family) = await BuildWithFamilyAsync();
        var userId = Guid.NewGuid();
        family.AddMember(MemberId.New(), MemberName.Create("Other"), MemberRole.Create(role), false, null, DateTime.UtcNow, userId);
        await db.SaveChangesAsync();
        var handler = BuildHandler(db);
        var act = () => handler.Handle(new UpdateFamilySettingsCommand(
            family.Id.Value, userId, "Family", null, null, null, "Europe/Madrid"), CancellationToken.None);
        await act.Should().ThrowAsync<FamilyException>().Where(e => e.Code == FamilyErrorCode.AccessDenied);
        family.TimeZoneId.Should().BeNull();
    }

    [Fact]
    public async Task Handle_EmptyName_ThrowsFamilyException()
    {
        var (db, family) = await BuildWithFamilyAsync();
        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new UpdateFamilySettingsCommand(family.Id.Value, ManagerUserId, "   ", null, null, null),
            CancellationToken.None);

        await act.Should().ThrowAsync<FamilyException>()
            .Where(e => e.Code == FamilyErrorCode.InvalidInput);
    }

    [Fact]
    public async Task Handle_InvalidLanguageCode_ThrowsFamilyException()
    {
        var (db, family) = await BuildWithFamilyAsync();
        var handler = BuildHandler(db, languages: new StubSupportedLanguageReader(["en"]));

        var act = () => handler.Handle(
            new UpdateFamilySettingsCommand(family.Id.Value, ManagerUserId, "Test", "xx", null, null),
            CancellationToken.None);

        await act.Should().ThrowAsync<FamilyException>()
            .Where(e => e.Code == FamilyErrorCode.InvalidInput);
    }

    [Fact]
    public async Task Handle_InvalidFirstDayOfWeek_ThrowsFamilyException()
    {
        var (db, family) = await BuildWithFamilyAsync();
        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new UpdateFamilySettingsCommand(family.Id.Value, ManagerUserId, "Test", null, "notaday", null),
            CancellationToken.None);

        await act.Should().ThrowAsync<FamilyException>()
            .Where(e => e.Code == FamilyErrorCode.InvalidInput);
    }

    [Fact]
    public async Task Handle_InvalidDateFormat_ThrowsFamilyException()
    {
        var (db, family) = await BuildWithFamilyAsync();
        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new UpdateFamilySettingsCommand(family.Id.Value, ManagerUserId, "Test", null, null, "invalid"),
            CancellationToken.None);

        await act.Should().ThrowAsync<FamilyException>()
            .Where(e => e.Code == FamilyErrorCode.InvalidInput);
    }

    [Fact]
    public async Task Handle_AccessDenied_ThrowsFamilyException()
    {
        var (db, family) = await BuildWithFamilyAsync();
        var auth = new StubFamilyAuthorizationService { CanAccess = false };
        var handler = BuildHandler(db, auth);

        var act = () => handler.Handle(
            new UpdateFamilySettingsCommand(family.Id.Value, ManagerUserId, "Test", null, null, null),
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
            new UpdateFamilySettingsCommand(Guid.NewGuid(), Guid.NewGuid(), "Test", null, null, null),
            CancellationToken.None);

        await act.Should().ThrowAsync<FamilyException>()
            .Where(e => e.Code == FamilyErrorCode.FamilyNotFound);
    }

    [Fact]
    public async Task Handle_EmitsFamilySettingsUpdatedEvent()
    {
        var (db, family) = await BuildWithFamilyAsync();
        var stubEvents = new StubEventLogWriter();
        var handler = new UpdateFamilySettingsCommandHandler(
            db, stubEvents, new StubFamilyAuthorizationService(), new StubSupportedLanguageReader());

        await handler.Handle(
            new UpdateFamilySettingsCommand(family.Id.Value, ManagerUserId, "New Name", null, null, null),
            CancellationToken.None);

        stubEvents.WrittenEvents.OfType<DomusMind.Domain.Family.Events.FamilySettingsUpdated>()
            .Should().HaveCount(1);
    }
}
