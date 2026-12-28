using System.Net;
using System.Net.Http.Json;
using DomusMind.Api.Tests.Platform;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Chats;
using DomusMind.Domain.Chats;
using DomusMind.Domain.Chats.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Modules.Chats;
using DomusMind.Modules.Chats.Persistence;
using DomusMind.Modules.Family.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Chats;

public sealed class RetiredChatAccessTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    [Fact]
    public async Task Earlier_participants_cannot_read_archived_threads_and_notices_stay_private()
    {
        var chatDatabase = Guid.NewGuid().ToString();
        await using var host = await AgentApiHost.StartAsync(database,
            configureServices: services =>
            {
                services.AddChatsHandlers();
                services.AddDbContext<ChatsDbContext>(options => options.UseInMemoryDatabase(chatDatabase));
                services.AddScoped<IFamilyAuthorizationService, FamilyAccess>();
            },
            configureApp: app => { app.MapChatsEndpoints(); return Task.CompletedTask; });

        await using var scope = host.Services.CreateAsyncScope();
        var roster = await scope.ServiceProvider.GetRequiredService<IHouseholdReader>()
            .GetMembersAsync(AgentApiHost.Household, CancellationToken.None);
        var owner = roster!.Single(member => member.AuthUserId == AgentApiHost.Alice).Id;
        var other = roster!.Single(member => member.AuthUserId == AgentApiHost.Brian).Id;
        var family = FamilyId.From(AgentApiHost.Household);
        var now = DateTime.UtcNow;
        var shared = ChatThread.Create(ChatThreadId.New(), family, "Earlier household thread", "Household", owner, [owner, other], now);
        var privateThread = ChatThread.Create(ChatThreadId.New(), family, "Earlier private thread", "Private", owner, [owner, other], now);
        var notice = ChatThread.CreateNotices(ChatThreadId.New(), family, owner, now);
        var chats = scope.ServiceProvider.GetRequiredService<ChatsDbContext>();
        chats.Threads.AddRange(shared, privateThread, notice);
        chats.Messages.AddRange(
            ChatMessage.PostMember(ChatMessageId.New(), shared.Id.Value, family, owner, "Earlier shared text", now),
            ChatMessage.PostMember(ChatMessageId.New(), privateThread.Id.Value, family, owner, "Earlier private text", now),
            ChatMessage.PostNotice(ChatMessageId.New(), notice.Id.Value, family, "Owl", "Current notice", now));
        await chats.SaveChangesAsync();

        using var list = await host.Client.SendAsync(host.AsMember(HttpMethod.Get,
            $"/api/chats?familyId={family.Value}", AgentApiHost.Alice));
        var threads = await list.Content.ReadFromJsonAsync<ChatThreadModel[]>();
        Assert.Equal(notice.Id.Value, Assert.Single(threads!).ChatThreadId);
        using var read = await host.Client.SendAsync(host.AsMember(HttpMethod.Get,
            $"/api/chats/{notice.Id.Value}/messages", AgentApiHost.Alice));
        Assert.Equal("Current notice", Assert.Single((await read.Content.ReadFromJsonAsync<ChatMessageModel[]>())!).Text);

        foreach (var thread in new[] { shared, privateThread })
        {
            using var archived = await host.Client.SendAsync(host.AsMember(HttpMethod.Get,
                $"/api/chats/{thread.Id.Value}/messages", AgentApiHost.Alice));
            Assert.Equal(HttpStatusCode.NotFound, archived.StatusCode);
        }
        using var forbidden = await host.Client.SendAsync(host.AsMember(HttpMethod.Get,
            $"/api/chats/{notice.Id.Value}/messages", AgentApiHost.Brian));
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal(3, await chats.Threads.CountAsync());
        Assert.Equal(3, await chats.Messages.CountAsync());
    }

    private sealed class FamilyAccess : IFamilyAuthorizationService
    {
        public Task<bool> CanAccessFamilyAsync(Guid userId, Guid familyId, CancellationToken cancellationToken = default) =>
            Task.FromResult(familyId == AgentApiHost.Household && (userId == AgentApiHost.Alice || userId == AgentApiHost.Brian));
    }
}
