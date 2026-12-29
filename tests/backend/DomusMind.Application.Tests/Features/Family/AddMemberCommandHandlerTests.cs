using static DomusMind.Modules.Family.AddMember;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Modules.Family.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Family;

public sealed class AddMemberCommandHandlerTests
{
    private static FamilyDbContext CreateDb()
        => new(new DbContextOptionsBuilder<FamilyDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static readonly Guid Manager = Guid.NewGuid();

    private static AddMemberCommandHandler BuildHandler(
        FamilyDbContext db,
        StubFamilyAuthorizationService? auth = null)
        => new(db, new FamilyEventLogWriter(db), auth ?? new StubFamilyAuthorizationService());

    private static async Task<(FamilyDbContext Db, Domain.Family.Family Family)> BuildWithFamilyAsync()
    {
        var db = CreateDb();
        var family = Domain.Family.Family.Create(
            FamilyId.New(),
            FamilyName.Create("Test Family"),
            null,
            DateTime.UtcNow);
        family.AddMember(MemberId.New(), MemberName.Create("Ana"), MemberRole.Adult, true, null, DateTime.UtcNow, Manager);
        db.Set<Domain.Family.Family>().Add(family);
        await db.SaveChangesAsync();
        return (db, family);
    }

    [Fact]
    public async Task Handle_WithValidInput_ReturnsMemberResponse()
    {
        var (db, family) = await BuildWithFamilyAsync();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new AddMemberCommand(family.Id.Value, "Alice", "Adult", null, false, Manager),
            CancellationToken.None);

        result.MemberId.Should().NotBeEmpty();
        result.FamilyId.Should().Be(family.Id.Value);
        result.Name.Should().Be("Alice");
        result.Role.Should().Be("Adult");
    }

    [Fact]
    public async Task Handle_PersistsMemberToDatabase()
    {
        var (db, family) = await BuildWithFamilyAsync();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new AddMemberCommand(family.Id.Value, "Bob", "Child", null, false, Manager),
            CancellationToken.None);

        var saved = await db.Set<FamilyMember>().FindAsync(MemberId.From(result.MemberId));
        saved.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_AccessDenied_ThrowsFamilyException()
    {
        var (db, family) = await BuildWithFamilyAsync();
        var auth = new StubFamilyAuthorizationService { CanAccess = false };
        var handler = BuildHandler(db, auth);

        var act = () => handler.Handle(
            new AddMemberCommand(family.Id.Value, "Charlie", "Adult", null, false, Guid.NewGuid()),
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
            new AddMemberCommand(Guid.NewGuid(), "Dave", "Adult", null, false, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<FamilyException>()
            .Where(e => e.Code == FamilyErrorCode.FamilyNotFound);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_EmptyMemberName_ThrowsFamilyException(string name)
    {
        var (db, family) = await BuildWithFamilyAsync();
        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new AddMemberCommand(family.Id.Value, name, "Adult", null, false, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<FamilyException>()
            .Where(e => e.Code == FamilyErrorCode.InvalidInput);
    }

    [Fact]
    public async Task Handle_InvalidRole_ThrowsFamilyException()
    {
        var (db, family) = await BuildWithFamilyAsync();
        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new AddMemberCommand(family.Id.Value, "Eve", "Owner", null, false, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<FamilyException>()
            .Where(e => e.Code == FamilyErrorCode.InvalidInput);
    }
}
