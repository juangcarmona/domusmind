using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.BackgroundJobs.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DomusMind.Api.Tests.Guardrails;

[Collection(ComposedAppCollection.Name)]
public sealed class TelegramHistoryAccessTests(ComposedApp app)
{
    [Fact]
    public async Task VerifiedGroupRefusesAnOutsiderAndAChildWithTheActualDeletionRevision()
    {
        var home = await Household.CreateAsync(app);
        using var host = app.WithTestServices(services =>
        {
            // The synthetic roster already has stream evidence. A live receiver would pause
            // the pairing on its first lease, racing the HTTP requests.
            services.Remove(services.Single(service => service.ServiceType == typeof(IHostedService)
                && service.ImplementationType == typeof(TelegramIngressWorker)));
            services.AddSingleton<ITelegramBotApi, Group>();
            services.AddSingleton<ITelegramStreamEvidence, Group>();
        });
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DomusMindDbContext>();
        var now = DateTime.UtcNow;
        var binding = Guid.NewGuid();
        var pairing = new TelegramPairingRecord
        {
            Id = Guid.NewGuid(), FamilyId = home.Id, ManagerUserId = home.Manager.UserId, ChatId = -71,
            BotId = 51, State = "Verified", AttestedAtUtc = now, CreatedAtUtc = now, EvidenceEpoch = 1,
            AttestedBindingIdsJson = JsonSerializer.Serialize(new[] { binding }),
        };
        db.Add(pairing);
        db.Add(new TelegramIdentityBindingRecord
        {
            Id = binding, PairingId = pairing.Id, FamilyId = home.Id, BotId = pairing.BotId,
            UserId = home.Child.UserId, PersonId = home.Child.MemberId, TelegramUserId = 61, ProvedAtUtc = now,
        });
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO telegram_conversation_history
                ("ExecutionId", "PairingId", "Generation", "BindingId", "BindingRevision", "MessageId", "SentAtUtc", "Request", "Proposal")
            VALUES ({Guid.NewGuid()}, {pairing.Id}, 1, {binding}, 1, 10, {now}, 'Library hours', false)
            """);

        using var client = host.CreateClient();
        var path = $"/api/families/{home.Id}/telegram/history";
        client.DefaultRequestHeaders.Authorization = home.Adult.Client.DefaultRequestHeaders.Authorization;
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(path)).StatusCode);
        client.DefaultRequestHeaders.Authorization = home.Child.Client.DefaultRequestHeaders.Authorization;
        var view = await client.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal("Library hours", view.GetProperty("exchanges")[0].GetProperty("request").GetString());
        var deletion = $"{path}/{view.GetProperty("pairingId")}/{view.GetProperty("revision")}";
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync(deletion)).StatusCode);
        Assert.Single((await client.GetFromJsonAsync<JsonElement>(path)).GetProperty("exchanges").EnumerateArray());
    }

    private sealed class Group : ITelegramBotApi, ITelegramStreamEvidence
    {
        public bool Enabled => true;
        public Task<TelegramBotIdentity> GetMeAsync(CancellationToken ct) => Task.FromResult(new TelegramBotIdentity(51, "fixture_bot"));
        public Task<TelegramChatIdentity> GetChatAsync(long chatId, CancellationToken ct) =>
            Task.FromResult(new TelegramChatIdentity(chatId, "group", "Fixture", false, false, false));
        public Task<int> GetMemberCountAsync(long chatId, CancellationToken ct) => Task.FromResult(2);
        public Task<TelegramChatMember> GetMemberAsync(long chatId, long userId, CancellationToken ct) =>
            Task.FromResult(new TelegramChatMember(userId, userId == 51, userId == 51 ? "administrator" : "member"));
        public Task<TelegramStreamEvidence> ReadAsync(long botId, CancellationToken ct) =>
            Task.FromResult(new TelegramStreamEvidence(true, 1));
    }
}
