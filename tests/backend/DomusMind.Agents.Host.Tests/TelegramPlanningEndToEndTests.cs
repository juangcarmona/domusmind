using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Removals.Contracts;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.BackgroundJobs.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace DomusMind.Agents.Host.Tests;

public sealed class TelegramPlanningEndToEndTests(AgentsDatabase database) : IClassFixture<AgentsDatabase>
{
    private const long Bot = 519;
    private const long Sender = 517;
    private const long Group = -100000517;
    private static readonly TelegramBotIdentity Identity = new(Bot, "fixture_bot");

    [Theory]
    [InlineData("no-facts")]
    [InlineData("available")]
    [InlineData("withdrawn")]
    public async Task An_agent_interprets_an_actor_bound_agenda_clarification_and_only_that_actor_can_confirm(string facts)
    {
        var date = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)).ToString("yyyy-MM-dd");
        var chat = new TestTelegram();
        var title = facts == "no-facts" ? "Ensayo" : "Comida y deportes";
        var model = new ScriptedModel
        {
            ChatScript = (request, _) =>
            {
                var modelName = request.GetProperty("model").GetString()!;
                var messages = request.GetProperty("messages").EnumerateArray().ToArray();
                if (request.TryGetProperty("tools", out var tools) && tools.ValueKind == JsonValueKind.Array)
                {
                    facts.Should().NotBe("no-facts");
                    tools.EnumerateArray().Select(tool => tool.GetProperty("function").GetProperty("name").GetString())
                        .Should().Equal(ToolNames.RecallRememberedFacts);
                    var recalled = messages.LastOrDefault(message => message.GetProperty("role").GetString() == "tool");
                    if (recalled.ValueKind == JsonValueKind.Undefined)
                        return Task.FromResult(ScriptedModel.ToolCalls(modelName, [(ToolNames.RecallRememberedFacts,
                            """{"query":"comida deportes"}""")]));

                    var body = recalled.GetProperty("content").ToString();
                    body.Should().Contain("anacardo, pistacho, avellana y nuez").And.Contain("adrenalina")
                        .And.Contain("Julia").And.NotContain("Hidden preference").And.NotContain("Other family");
                    return Task.FromResult(ScriptedModel.Text(modelName, "Done."));
                }

                var text = messages.Last().GetProperty("content").ToString();
                return Task.FromResult(ScriptedModel.Text(modelName, text.Contains("20:00", StringComparison.Ordinal)
                    ? $$$"""{"status":"proposed","kind":"agenda.create","arguments":{"title":"{{{title}}}","date":"{{{date}}}","time":"20:00"}}"""
                    : """{"status":"clarify","reason":"ambiguous_time"}"""));
            },
        };
        await using var trip = await CoordinationTrip.StartAsync(database, model, new()
        {
            ["Telegram:NativePlanningEnabled"] = "true",
            ["Telegram:ShoppingConfirmationEnabled"] = "true",
        }, services =>
        {
            services.Replace(ServiceDescriptor.Singleton<ITelegramBotApi>(chat));
            services.Replace(ServiceDescriptor.Singleton<ITelegramMessages>(chat));
            var workers = services.Where(service => service.ImplementationType == typeof(TelegramAnswerWorker)
                || service.ImplementationType == typeof(TelegramIngressWorker)).ToArray();
            foreach (var worker in workers) services.Remove(worker);
        }, onboardHousehold: false);
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(75));
        var ct = limit.Token;
        using var familyResponse = await trip.Member.PostAsJsonAsync("/api/families", new { name = "Fixture", primaryLanguageCode = "es" }, ct);
        familyResponse.IsSuccessStatusCode.Should().BeTrue(await familyResponse.Content.ReadAsStringAsync(ct));
        var family = (await familyResponse.Content.ReadFromJsonAsync<JsonElement>(ct)).GetProperty("familyId").GetGuid();
        using var onboarding = await trip.Member.PostAsJsonAsync($"/api/families/{family}/onboarding",
            new { selfName = "Fixture owner", additionalMembers = Array.Empty<object>() }, ct);
        onboarding.IsSuccessStatusCode.Should().BeTrue(await onboarding.Content.ReadAsStringAsync(ct));
        using var settings = await trip.Member.PutAsJsonAsync($"/api/families/{family}/settings",
            new { name = "Fixture", primaryLanguageCode = "es", timeZoneId = "Europe/Madrid" }, ct);
        settings.IsSuccessStatusCode.Should().BeTrue(await settings.Content.ReadAsStringAsync(ct));
        var (person, user) = await MemberAsync(trip.CoreConnection, family, ct);
        var allergy = Guid.NewGuid();
        if (facts != "no-facts") await RememberFixtureFactsAsync(trip.CoreConnection, family, user, allergy, ct);

        var process = trip.CoreServices.GetRequiredService<TelegramProcessIdentity>();
        long epoch;
        await using (var scope = trip.CoreServices.CreateAsyncScope())
        {
            var stream = await scope.ServiceProvider.GetRequiredService<TelegramStreamStore>().AcquireAsync(Bot, process.Id, ct);
            epoch = stream!.Epoch;
            var db = scope.ServiceProvider.GetRequiredService<DomusMindDbContext>();
            var pairing = Guid.NewGuid();
            var binding = Guid.NewGuid();
            db.Set<TelegramPairingRecord>().Add(new()
            {
                Id = pairing, FamilyId = family, BotId = Bot, BotUsername = Identity.Username, ChatId = Group,
                State = "Verified", ManagerUserId = user, EvidenceEpoch = epoch, AttestedAtUtc = DateTime.UtcNow,
                CreatedAtUtc = DateTime.UtcNow, AttestedBindingIdsJson = JsonSerializer.Serialize(new[] { binding }),
                FamilyActionAuthorizerUserId = user, FamilyActionConsentGeneration = 1, FamilyActionConsentRevision = 1,
                FamilyActionDisclosureRevision = TelegramShoppingAuthority.CurrentFamilyActionDisclosure,
            });
            db.Set<TelegramIdentityBindingRecord>().Add(new()
            {
                Id = binding, PairingId = pairing, FamilyId = family, UserId = user, PersonId = person,
                BotId = Bot, TelegramUserId = Sender, ProvedAtUtc = DateTime.UtcNow,
            });
            await db.SaveChangesAsync(ct);
        }

        await trip.StartHostAsync();
        var clarification = await ReplyAsync(1, Sender, $"@fixture_bot añade que el {date} tengo {title.ToLowerInvariant()} a las 8");
        clarification!.Value.Text.Should().Contain("08:00").And.Contain("20:00");
        (await ReplyAsync(2, Sender + 1, "20:00", clarification.Value.Id)).Should().BeNull();
        var offer = await ReplyAsync(3, Sender, "20:00", clarification.Value.Id);
        if (facts == "withdrawn")
        {
            offer.Should().Be(clarification);
            (await trip.CountAsync("SELECT count(*) FROM calendar.calendar_events")).Should().Be(0);
            return;
        }
        offer!.Value.Text.Should().Contain($"«{title}»").And.Contain("20:00");
        if (facts == "available")
            offer.Value.Text.Should().Contain("anacardo, pistacho, avellana y nuez").And.Contain("adrenalina").And.Contain("Julia")
                .And.NotContain("Hidden preference").And.NotContain("Other family");
        (await trip.CountAsync("SELECT count(*) FROM calendar.calendar_events")).Should().Be(0);
        (await ReplyAsync(4, Sender + 1, "sí", offer.Value.Id)).Should().BeNull();
        (await ReplyAsync(5, Sender, "sí", offer.Value.Id))!.Value.Text.Should().Contain(title);
        (await ReplyAsync(6, Sender, "sí", offer.Value.Id)).Should().BeNull();
        (await trip.CountAsync("SELECT count(*) FROM calendar.calendar_events")).Should().Be(1);
        (await trip.CountAsync($$"""
            SELECT count(*) FROM platform.work_items WHERE kind = 'telegram-family-planning'
              AND status = 'completed' AND payload ? 'reference' AND payload->>'familyId' = '{{family:D}}'
              AND NOT payload ? 'text' AND outcome = '{}'::jsonb
            """)).Should().Be(2);

        async Task<(long Id, string Text)?> ReplyAsync(long update, long sender, string text, long? reply = null)
        {
            await using var scope = trip.CoreServices.CreateAsyncScope();
            var services = scope.ServiceProvider;
            var message = new TelegramOriginalText(Group, sender, 100 + update, DateTime.UtcNow,
                text, null, reply is null, StartsWithBotMention: reply is null, ReplyToBotMessageId: reply);
            await services.GetRequiredService<TelegramUpdateProcessor>().ProcessAsync(Identity, process.Id, epoch,
                [new TelegramIngressUpdate(update, null, message)], ct);
            var id = await services.GetRequiredService<DomusMindDbContext>().Set<TelegramExecutionRecord>().AsNoTracking()
                .Where(entry => entry.UpdateId == update).Select(entry => (Guid?)entry.Id).SingleOrDefaultAsync(ct);
            if (id is null) return null;
            var produced = await services.GetRequiredService<TelegramAnswerExecution>().ProduceAsync(id.Value, ct);
            if (!produced)
            {
                var state = await services.GetRequiredService<DomusMindDbContext>().Set<TelegramExecutionRecord>().AsNoTracking()
                    .Where(entry => entry.Id == id).Select(entry => new { entry.State, entry.Reason }).SingleAsync(ct);
                produced.Should().BeTrue($"update {update} reached {state.State} ({state.Reason})");
            }
            if (update == 3 && facts == "withdrawn")
                await services.GetRequiredService<IRemovalLedger>().RecordAsync(
                    new("knowledge-remembered-fact", allergy.ToString("D"), RemovalReasons.Withdrawn, true), ct);
            await services.GetRequiredService<TelegramResultDelivery>().DeliverAsync(id.Value, ct);
            return chat.Last;
        }
    }

    private static async Task RememberFixtureFactsAsync(string connection, Guid family, Guid account, Guid allergy, CancellationToken ct)
    {
        await using var db = new NpgsqlConnection(connection);
        await db.OpenAsync(ct);
        await using var insert = new NpgsqlCommand("""
            INSERT INTO knowledge.remembered_facts
                (id, family_id, speaker_account_id, subject_member_id, audience, topic, statement, confirmed_at, requires_consent, approved_by_account_id)
            VALUES
                (@allergy, @family, @account, gen_random_uuid(), 'family', 'comida', @precaution, now(), true, @account),
                (gen_random_uuid(), @family, @account, gen_random_uuid(), 'family', 'deportes', @preference, now(), false, null),
                (gen_random_uuid(), @family, @account, gen_random_uuid(), 'personal', 'deportes', 'Hidden preference', now(), false, null),
                (gen_random_uuid(), gen_random_uuid(), @account, gen_random_uuid(), 'family', 'deportes', 'Other family', now(), false, null)
            """, db);
        insert.Parameters.AddWithValue("allergy", allergy);
        insert.Parameters.AddWithValue("family", family);
        insert.Parameters.AddWithValue("account", account);
        insert.Parameters.AddWithValue("precaution", "Juanito tiene alergia al anacardo, pistacho, avellana y nuez. Llevar su adrenalina según el plan familiar.");
        insert.Parameters.AddWithValue("preference", "A Julia no le gustan los deportes de riesgo. Consulta con Julia antes de proponerlos.");
        await insert.ExecuteNonQueryAsync(ct);
    }

    private static async Task<(Guid Person, Guid User)> MemberAsync(string connection, Guid family, CancellationToken ct)
    {
        await using var connect = new NpgsqlConnection(connection);
        await connect.OpenAsync(ct);
        await using var command = new NpgsqlCommand("SELECT id, auth_user_id FROM family.family_members WHERE family_id = @family", connect);
        command.Parameters.AddWithValue("family", family);
        await using var rows = await command.ExecuteReaderAsync(ct);
        (await rows.ReadAsync(ct)).Should().BeTrue();
        return (rows.GetGuid(0), rows.GetGuid(1));
    }

    private sealed class TestTelegram : ITelegramBotApi, ITelegramMessages
    {
        public (long Id, string Text) Last { get; private set; } = (700, "");
        public bool Enabled => true;
        public Task<TelegramBotIdentity> GetMeAsync(CancellationToken ct) => Task.FromResult(Identity);
        public Task<TelegramChatIdentity> GetChatAsync(long chatId, CancellationToken ct) =>
            Task.FromResult(new TelegramChatIdentity(chatId, "supergroup", "Fixture", false, false, false));
        public Task<int> GetMemberCountAsync(long chatId, CancellationToken ct) => Task.FromResult(2);
        public Task<TelegramChatMember> GetMemberAsync(long chatId, long userId, CancellationToken ct) =>
            Task.FromResult(new TelegramChatMember(userId, userId == Bot, userId == Bot ? "administrator" : "creator"));

        public Task AnswerCallbackAsync(string id, CancellationToken ct) => Task.CompletedTask;
        public Task RemoveButtonsAsync(long chatId, long messageId, CancellationToken ct) => Task.CompletedTask;
        public Task<TelegramSendResult> SendWithButtonsAsync(long chatId, string text, long? replyToMessageId,
            IReadOnlyList<TelegramInlineButton> buttons, CancellationToken ct) => SendPlainAsync(chatId, text, replyToMessageId, ct);
        public Task<TelegramSendResult> SendPlainAsync(long chatId, string text, long? replyToMessageId, CancellationToken ct)
        {
            chatId.Should().Be(Group);
            Last = (Last.Id + 1, text);
            return Task.FromResult(new TelegramSendResult("Confirmed", "", Last.Id));
        }
    }
}
