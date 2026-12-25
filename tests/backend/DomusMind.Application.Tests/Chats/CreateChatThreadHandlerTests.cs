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
        var creator = new ChatHouseholdMember(Guid.NewGuid(), userId, "Alex", true);
        var other = new ChatHouseholdMember(Guid.NewGuid(), null, "Sam", false);

        var handler = new CreateChatThread.Handler(db, new StubEventLogWriter(),
            new Roster(creator, other), new StubFamilyAuthorizationService());
        var result = await handler.Handle(new CreateChatThread.Command(familyId.Value, "Household", "Household",
            [creator.Id], userId), CancellationToken.None);

        result.ParticipantMemberIds.Should().BeEquivalentTo([creator.Id, other.Id]);
    }

    private sealed class Roster(params ChatHouseholdMember[] members) : IChatHouseholdMembers
    {
        public Task<IReadOnlyList<ChatHouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<ChatHouseholdMember>?>(members);
    }
}
