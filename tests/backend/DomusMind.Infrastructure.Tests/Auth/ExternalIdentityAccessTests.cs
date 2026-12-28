using DomusMind.Application.Abstractions.Security;
using DomusMind.Infrastructure.Auth;
using DomusMind.Modules.Setup.Contracts;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Tests;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DomusMind.Infrastructure.Tests.Auth;

public sealed class ExternalIdentityPostgresFactAttribute : FactAttribute
{
    public ExternalIdentityPostgresFactAttribute()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES")))
            Skip = "Set DOMUSMIND_TEST_POSTGRES for real database identity qualification.";
    }
}

public sealed class ExternalIdentityAccessTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private const string Issuer = "https://identity.example.invalid/realms/household";

    [ExternalIdentityPostgresFact]
    public async Task InvitationsRequireVerifiedEmailAreSingleUseAndBindingSurvivesEmailChange()
    {
        await using var fixture = await Fixture.Create();
        var db = fixture.Db;
        var access = fixture.Access;
        var id = Guid.NewGuid();
        db.AuthUsers.Add(new AuthUser { UserId = id, Email = "member@example.invalid", PasswordHash = "old-private-hash", CreatedAtUtc = DateTime.UtcNow });
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync(Ct);
        var identity = new ExternalIdentity(Issuer, "member-subject", "member@example.invalid", true);
        Assert.Null(await access.FindAsync(identity, Ct));
        var invitation = await access.InviteAsync(id, identity.Email!, Ct);
        Assert.Null(await access.AcceptAsync(identity with { EmailVerified = false }, invitation.Token, Ct));
        Assert.Null(await access.AcceptAsync(identity with { Email = "other@example.invalid" }, invitation.Token, Ct));
        var session = await access.AcceptAsync(identity, invitation.Token, Ct);
        Assert.Equal(id, session!.UserId);
        Assert.Null(await access.AcceptAsync(identity, invitation.Token, Ct));
        Assert.Equal(id, (await access.FindAsync(identity with { Email = "changed@example.invalid", EmailVerified = false }, Ct))!.UserId);
        Assert.Null(await access.FindAsync(identity with { Issuer = "https://another.example.invalid" }, Ct));
        Assert.Equal("", (await db.AuthUsers.FindAsync(id))!.PasswordHash);
        Assert.True(await access.IsCurrentAsync(id, session.Version, Ct));
        var users = new AuthUserRepository(db);
        await users.DisableUserAsync(id, Ct);
        Assert.False(await access.IsCurrentAsync(id, session.Version, Ct));
        await users.EnableUserAsync(id, Ct);
        Assert.False(await access.IsCurrentAsync(id, session.Version, Ct));
        Assert.NotNull(await access.FindAsync(identity, Ct));
    }

    [ExternalIdentityPostgresFact]
    public async Task ReplacementRevocationExpiryAndDuplicateIdentityCannotGrantAccess()
    {
        await using var f = await Fixture.Create();
        var id = Guid.NewGuid();
        f.Db.AuthUsers.Add(new AuthUser { UserId = id, Email = "member@example.invalid", PasswordHash = "", CreatedAtUtc = DateTime.UtcNow });
        await f.Db.SaveChangesAsync(Ct);
        var identity = new ExternalIdentity(Issuer, "subject", "member@example.invalid", true);
        var old = await f.Access.InviteAsync(id, identity.Email!, Ct);
        var replacement = await f.Access.InviteAsync(id, identity.Email!, Ct);
        Assert.Null(await f.Access.AcceptAsync(identity, old.Token, Ct));
        await f.Access.RevokeAsync(id, Ct);
        Assert.Null(await f.Access.AcceptAsync(identity, replacement.Token, Ct));
        var expired = await f.Access.InviteAsync(id, identity.Email!, Ct);
        await f.Db.Set<ExternalAccessInvitation>().Where(x => x.UserId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ExpiresAtUtc, DateTime.UtcNow.AddSeconds(-1)), Ct);
        Assert.Null(await f.Access.AcceptAsync(identity, expired.Token, Ct));
        // A provider subject can never be reassigned to another person, even with a valid invitation.
        f.Db.AuthUsers.Add(new AuthUser { UserId = Guid.NewGuid(), Email = "bound@example.invalid", PasswordHash = "", CreatedAtUtc = DateTime.UtcNow,
            ExternalIssuer = Issuer, ExternalSubject = identity.Subject });
        await f.Db.SaveChangesAsync(Ct);
        var duplicate = await f.Access.InviteAsync(id, identity.Email!, Ct);
        Assert.Null(await f.Access.AcceptAsync(identity, duplicate.Token, Ct));
    }

    [ExternalIdentityPostgresFact]
    public async Task FirstAdministratorMustMatchOperatorDesignationAndCannotBeRedesignated()
    {
        await using var f = await Fixture.Create();
        await f.Access.DesignateAdministratorAsync("owner@example.invalid", Ct);
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Access.DesignateAdministratorAsync("attacker@example.invalid", Ct));
        var identity = new ExternalIdentity(Issuer, "owner-subject", "owner@example.invalid", true);
        Assert.Null(await f.Access.ClaimAdministratorAsync(identity with { Email = "attacker@example.invalid" }, Ct));
        Assert.Null(await f.Access.ClaimAdministratorAsync(identity with { EmailVerified = false }, Ct));
        Assert.NotNull(await f.Access.ClaimAdministratorAsync(identity, Ct));
        Assert.Null(await f.Access.ClaimAdministratorAsync(identity with { Subject = "different-subject" }, Ct));
        Assert.Empty(await f.Db.Families.ToListAsync(Ct));
    }

    private sealed class TestInitializationState : ISystemInitializationState
    {
        private bool _initialized;
        public Task<bool> IsInitializedAsync(CancellationToken cancellationToken) => Task.FromResult(_initialized);
        public Task MarkInitializedAsync(CancellationToken cancellationToken) { _initialized = true; return Task.CompletedTask; }
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly MigratedTestDatabase _database;
        public DomusMindDbContext Db { get; }
        private readonly TestInitializationState state = new();
        public ExternalIdentityAccess Access => new(Db, state);
        private Fixture(MigratedTestDatabase database)
        {
            _database = database;
            Db = new DomusMindDbContext(new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(database.ConnectionString).Options);
        }
        public static async Task<Fixture> Create() =>
            new(await MigratedTestDatabase.CreateAsync(Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES")!));
        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await _database.DisposeAsync();
        }
    }
}
