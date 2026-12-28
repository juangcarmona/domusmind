using DomusMind.Modules.Family.Contracts;
using DomusMind.Application.Tests.Features.Family;
using DomusMind.Domain.Family;
using DomusMind.Modules.Chats;
using DomusMind.Modules.Chats.Contracts;
using DomusMind.Modules.Chats.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Chats;

public sealed class CreateChatThreadHandlerTests
{
    [Fact]
    public async Task Handle_HouseholdThread_IncludesEveryHouseholdMember()
    {
        var db = new ChatsDbContext(new DbContextOptionsBuilder<ChatsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var familyId = FamilyId.New();
        var userId = Guid.NewGuid();
        var creator = new HouseholdMember(Guid.NewGuid(), "Alex", "Alex", userId, "Adult", true);
        var other = new HouseholdMember(Guid.NewGuid(), "Sam", "Sam", null, "Adult", false);

        var handler = new CreateChatThread.Handler(db, new StubEventLogWriter(),
            new Roster(creator, other), new StubFamilyAuthorizationService());
        var result = await handler.Handle(new CreateChatThread.Command(familyId.Value, "Household", "Household",
            [creator.Id], userId), CancellationToken.None);

        result.ParticipantMemberIds.Should().BeEquivalentTo([creator.Id, other.Id]);
    }

    private sealed class Roster(params HouseholdMember[] members) : IHouseholdReader
    {
        public Task<IReadOnlyList<HouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<HouseholdMember>?>(members);

        public Task<HouseholdMember?> FindMemberAsync(Guid familyId, Guid memberId, CancellationToken ct) => throw new NotSupportedException();
        public Task<HouseholdMember?> FindMemberAsync(Guid memberId, CancellationToken ct) => throw new NotSupportedException();
        public Task<HouseholdMember?> FindMemberByAccountAsync(Guid familyId, Guid userId, CancellationToken ct) => throw new NotSupportedException();
        public Task<HouseholdMember?> FindMemberByAccountAsync(Guid userId, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> HasMemberAsync(Guid familyId, Guid memberId, CancellationToken ct) => throw new NotSupportedException();
        public Task<HouseholdSettings?> GetSettingsAsync(Guid familyId, CancellationToken ct) => throw new NotSupportedException();
    }
}
