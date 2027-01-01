using static DomusMind.Modules.Family.RegenerateTemporaryPassword;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Auth;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Application.Tests.Features.Auth;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Modules.Family.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Family;

public sealed class RegenerateTemporaryPasswordCommandHandlerTests
{
    private static FamilyDbContext CreateDb()
        => new(new DbContextOptionsBuilder<FamilyDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static RegenerateTemporaryPasswordCommandHandler BuildHandler(
        FamilyDbContext db,
        InMemoryAuthUserRepository? users = null,
        StubFamilyAuthorizationService? auth = null,
        IRefreshTokenService? refreshTokens = null,
        StubTemporaryPasswordGenerator? passwordGen = null)
        => new(
            db,
            new StubFamilyMutationLock(),
            auth ?? new StubFamilyAuthorizationService(),
            users ?? new InMemoryAuthUserRepository(),
            new StubPasswordHasher(),
            passwordGen ?? new StubTemporaryPasswordGenerator(),
            refreshTokens ?? new StubRefreshTokenService());

    private static async Task<(FamilyDbContext Db, Domain.Family.Family Family, Guid ManagerUserId, Guid LinkedUserId, Guid TargetMemberId)>
        BuildFamilyWithLinkedMemberAsync()
    {
        var db = CreateDb();
        var managerUserId = Guid.NewGuid();
        var linkedUserId = Guid.NewGuid();
        var targetMemberId = MemberId.New();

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

        family.AddMember(
            targetMemberId,
            MemberName.Create("Bob"),
            MemberRole.Adult,
            isManager: false,
            birthDate: null,
            DateTime.UtcNow,
            authUserId: linkedUserId);

        db.Set<Domain.Family.Family>().Add(family);
        await db.SaveChangesAsync();
        family.ClearDomainEvents();
        return (db, family, managerUserId, linkedUserId, targetMemberId.Value);
    }

    [Fact]
    public async Task Handle_ReturnsNewTemporaryPassword()
    {
        var (db, family, managerUserId, _, targetMemberId) = await BuildFamilyWithLinkedMemberAsync();
        var passwordGen = new StubTemporaryPasswordGenerator("NewTemp99");
        var handler = BuildHandler(db, passwordGen: passwordGen);

        var result = await handler.Handle(
            new RegenerateTemporaryPasswordCommand(family.Id.Value, targetMemberId, managerUserId),
            CancellationToken.None);

        result.TemporaryPassword.Should().Be("NewTemp99");
        result.MustChangePassword.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_UpdatesPasswordHash()
    {
        var (db, family, managerUserId, linkedUserId, targetMemberId) = await BuildFamilyWithLinkedMemberAsync();
        var userRepo = new InMemoryAuthUserRepository(
        [
            new AuthUserRecord(linkedUserId, "bob@home.local", "HASHED:OldPass", false),
        ]);
        var passwordGen = new StubTemporaryPasswordGenerator("NewPass");
        var handler = BuildHandler(db, users: userRepo, passwordGen: passwordGen);

        await handler.Handle(
            new RegenerateTemporaryPasswordCommand(family.Id.Value, targetMemberId, managerUserId),
            CancellationToken.None);

        var user = userRepo.Users.Single(u => u.UserId == linkedUserId);
        user.PasswordHash.Should().Be("HASHED:NewPass");
        user.MustChangePassword.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_RevokesAllRefreshTokens()
    {
        var (db, family, managerUserId, linkedUserId, targetMemberId) = await BuildFamilyWithLinkedMemberAsync();
        var refreshTracking = new TrackingRefreshTokenService();
        var handler = BuildHandler(db, refreshTokens: refreshTracking);

        await handler.Handle(
            new RegenerateTemporaryPasswordCommand(family.Id.Value, targetMemberId, managerUserId),
            CancellationToken.None);

        refreshTracking.RevokedUserId.Should().Be(linkedUserId);
    }

    [Fact]
    public async Task Handle_NonManager_ThrowsAccessDenied()
    {
        var (db, family, _, _, targetMemberId) = await BuildFamilyWithLinkedMemberAsync();
        var nonManagerUserId = Guid.NewGuid();

        var nmMemberId = MemberId.New();
        family.AddMember(nmMemberId, MemberName.Create("Nonmanager"), MemberRole.Adult,
            isManager: false, birthDate: null, DateTime.UtcNow, authUserId: nonManagerUserId);
        await db.SaveChangesAsync();
        family.ClearDomainEvents();

        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new RegenerateTemporaryPasswordCommand(family.Id.Value, targetMemberId, nonManagerUserId),
            CancellationToken.None);

        await act.Should().ThrowAsync<FamilyException>()
            .Where(e => e.Code == FamilyErrorCode.AccessDenied);
    }

    [Fact]
    public async Task Handle_MemberWithoutAccount_ThrowsInvalidInput()
    {
        var (db, family, managerUserId, _, _) = await BuildFamilyWithLinkedMemberAsync();

        var noAccountMemberId = MemberId.New();
        family.AddMember(noAccountMemberId, MemberName.Create("Carol"), MemberRole.Adult,
            isManager: false, birthDate: null, DateTime.UtcNow, authUserId: null);
        await db.SaveChangesAsync();
        family.ClearDomainEvents();

        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new RegenerateTemporaryPasswordCommand(family.Id.Value, noAccountMemberId.Value, managerUserId),
            CancellationToken.None);

        await act.Should().ThrowAsync<FamilyException>()
            .Where(e => e.Code == FamilyErrorCode.InvalidInput);
    }

    private sealed class TrackingRefreshTokenService : IRefreshTokenService
    {
        public Guid? RevokedUserId { get; private set; }

        public Task<string> CreateAsync(Guid userId, CancellationToken ct)
            => Task.FromResult($"token-{userId}");

        public Task<RotateRefreshTokenResult> ValidateAndRotateAsync(string token, CancellationToken ct)
            => Task.FromResult(new RotateRefreshTokenResult(false, null, null, null));

        public Task RevokeAsync(string token, CancellationToken ct) => Task.CompletedTask;

        public Task RevokeAllForUserAsync(Guid userId, CancellationToken ct)
        {
            RevokedUserId = userId;
            return Task.CompletedTask;
        }
    }
}
