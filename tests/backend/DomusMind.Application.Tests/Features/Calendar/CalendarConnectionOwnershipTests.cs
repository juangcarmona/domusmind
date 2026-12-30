using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using DomusMind.Modules.Calendar.Integrations;
using DomusMind.Modules.Family.Contracts;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace DomusMind.Application.Tests.Features.Calendar;

public sealed class CalendarConnectionOwnershipTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task OtherMembersManagersAndOtherHouseholdsCannotManageConnections(bool manager, bool anotherHousehold)
    {
        var db = CreateDb();
        var family = Guid.NewGuid(); var owner = Guid.NewGuid(); var caller = Guid.NewGuid(); var connection = Guid.NewGuid();
        var household = new Household(anotherHousehold ? Guid.NewGuid() : family, Guid.NewGuid(), caller, manager);
        var authorization = new StubCalendarAuthorizationService();
        var auth = new StubExternalCalendarAuthService();
        IExternalCalendarProviderClient provider = null!;
        var lease = new StubExternalCalendarSyncLeaseService();
        var writer = new StubCalendarEventLogWriter();
        var calls = new Func<Task>[]
        {
            async () => await new StartOutlookAuthorization.Handler(db, household, authorization, auth).Handle(new(family, owner, "https://example.test", caller), default),
            async () => await new ConnectExternalCalendarAccount.Handler(db, writer, authorization, household, auth, provider, NullLogger<ConnectExternalCalendarAccount.Handler>.Instance).Handle(new(family, owner, "code", "state", "https://example.test", null, caller), default),
            async () => await new ConfigureExternalCalendarConnection.Handler(db, writer, authorization, household, NullLogger<ConfigureExternalCalendarConnection.Handler>.Instance).Handle(new(family, owner, connection, [], 90, true, 60, caller), default),
            async () => await new DisconnectExternalCalendarConnection.Handler(db, writer, authorization, household, auth, NullLogger<DisconnectExternalCalendarConnection.Handler>.Instance).Handle(new(family, owner, connection, caller), default),
            async () => await new SyncExternalCalendarConnection.Handler(db, writer, authorization, household, auth, provider, lease, NullLogger<SyncExternalCalendarConnection.Handler>.Instance).Handle(new(family, owner, connection, "manual", caller), default),
            async () => await new SyncMemberExternalCalendarConnections.Handler(db, authorization, household, lease, new NoDispatcher(), NullLogger<SyncMemberExternalCalendarConnections.Handler>.Instance).Handle(new(family, owner, "manual", caller), default),
            async () => await new GetMemberExternalCalendarConnections.Handler(db, authorization, household).Handle(new(family, owner, caller), default),
            async () => await new GetExternalCalendarConnectionDetail.Handler(db, authorization, household, auth, provider, NullLogger<GetExternalCalendarConnectionDetail.Handler>.Instance).Handle(new(family, owner, connection, caller), default),
        };
        foreach (var call in calls)
            (await call.Should().ThrowAsync<CalendarException>()).Which.Code.Should().Be(CalendarErrorCode.AccessDenied);
    }

    [Fact]
    public async Task LinkedOwnerCanReadTheirConnectionAndCrossHouseholdRowsAreExcluded()
    {
        var db = CreateDb(); var family = FamilyId.New(); var member = MemberId.New();
        var user = Guid.NewGuid(); var now = DateTime.UtcNow;
        var connection = ExternalCalendarConnectionId.New();
        db.Set<ExternalCalendarConnection>().AddRange(
            ExternalCalendarConnection.Connect(connection, family, member, ExternalCalendarProvider.Microsoft, "own", "owner@example.test", null, null, now),
            ExternalCalendarConnection.Connect(ExternalCalendarConnectionId.New(), FamilyId.New(), member, ExternalCalendarProvider.Microsoft, "other", "other@example.test", null, null, now));
        await db.SaveChangesAsync();
        var household = new Household(family.Value, member.Value, user, false);
        var handler = new GetExternalCalendarConnectionDetail.Handler(db, new StubCalendarAuthorizationService(), household,
            new StubExternalCalendarAuthService(null), null!, NullLogger<GetExternalCalendarConnectionDetail.Handler>.Instance);
        var result = await handler.Handle(new(family.Value, member.Value, connection.Value, user), default);
        result.AccountEmail.Should().Be("owner@example.test");
        Func<Task> otherFamily = async () => await handler.Handle(new(Guid.NewGuid(), member.Value, connection.Value, user), default);
        await otherFamily.Should().ThrowAsync<CalendarException>();
    }

    [Fact]
    public async Task ManagerSeesOnlyStatusAndOnlyForMembersOfThatHousehold()
    {
        var db = CreateDb();
        var family = FamilyId.New(); var member = MemberId.New(); var otherFamily = FamilyId.New();
        var user = Guid.NewGuid(); var manager = Guid.NewGuid(); var now = DateTime.UtcNow;
        db.Set<ExternalCalendarConnection>().AddRange(
            ExternalCalendarConnection.Connect(ExternalCalendarConnectionId.New(), family, member, ExternalCalendarProvider.Microsoft, "account", "secret@example.test", "Secret", "tenant", now),
            ExternalCalendarConnection.Connect(ExternalCalendarConnectionId.New(), otherFamily, member, ExternalCalendarProvider.Microsoft, "other", "other@example.test", null, null, now));
        await db.SaveChangesAsync();
        var household = new Household(family.Value, manager, user, true, [member.Value, manager]);
        var handler = new GetHouseholdCalendarConnectionStatuses.Handler(db, new StubCalendarAuthorizationService(), household);
        var result = await handler.Handle(new(family.Value, user), default);
        result.Should().ContainSingle(x => x.MemberId == member.Value);
        System.Text.Json.JsonSerializer.Serialize(result).Should().NotContain("secret").And.NotContain("example.test").And.NotContain("tenant");
        var nonManager = new GetHouseholdCalendarConnectionStatuses.Handler(db, new StubCalendarAuthorizationService(), new Household(family.Value, manager, user, false));
        Func<Task> denied = async () => await nonManager.Handle(new(family.Value, user), default);
        await denied.Should().ThrowAsync<CalendarException>();
        var childManager = new GetHouseholdCalendarConnectionStatuses.Handler(db, new StubCalendarAuthorizationService(), new Household(family.Value, manager, user, true, role: "Child"));
        Func<Task> childDenied = async () => await childManager.Handle(new(family.Value, user), default);
        await childDenied.Should().ThrowAsync<CalendarException>();
    }

    private static CalendarDbContext CreateDb() => new(new DbContextOptionsBuilder<CalendarDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private sealed class NoDispatcher : ICommandDispatcher
    {
        public Task<T> Dispatch<T>(ICommand<T> command, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class Household(Guid family, Guid member, Guid user, bool manager, Guid[]? members = null, string role = "Adult") : IHouseholdReader
    {
        public Task<HouseholdMember?> FindMemberByAccountAsync(Guid f, Guid u, CancellationToken ct) => Task.FromResult<HouseholdMember?>(f == family && u == user ? new(member, "Test", "Test", user, role, manager) : null);
        public Task<IReadOnlyList<HouseholdMember>?> GetMembersAsync(Guid f, CancellationToken ct) => Task.FromResult<IReadOnlyList<HouseholdMember>?>(f == family ? (members ?? [member]).Select(m => new HouseholdMember(m, "Test", "Test", null, "Adult", false)).ToList() : null);
        public Task<HouseholdMember?> FindMemberAsync(Guid f, Guid m, CancellationToken ct) => throw new NotSupportedException();
        public Task<HouseholdMember?> FindMemberAsync(Guid m, CancellationToken ct) => throw new NotSupportedException();
        public Task<HouseholdMember?> FindMemberByAccountAsync(Guid u, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> HasMemberAsync(Guid f, Guid m, CancellationToken ct) => throw new NotSupportedException();
        public Task<HouseholdSettings?> GetSettingsAsync(Guid f, CancellationToken ct) => throw new NotSupportedException();
    }
}
