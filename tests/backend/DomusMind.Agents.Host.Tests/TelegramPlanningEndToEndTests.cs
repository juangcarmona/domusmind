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
    [InlineData("named-coordinator")]
    [InlineData("agenda-assignment")]
    [InlineData("agenda-assignment-fallback")]
    [InlineData("agenda-assignment-revoked")]
    [InlineData("agenda-assignment-revoked-before-delivery")]
    [InlineData("available")]
    [InlineData("withdrawn")]
    [InlineData("grant-revoked")]
    public async Task Scripted_tools_offer_one_plan_under_group_authority_and_only_the_requester_can_confirm(string facts)
    {
        var date = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)).ToString("yyyy-MM-dd");
        var chat = new TestTelegram();
        const string title = "Synthetic plan";
        var scheduled = facts.StartsWith("agenda-assignment", StringComparison.Ordinal);
        const string prompt = "Todos los días a las 8, resume la Agenda del grupo por persona y añade un chiste.";
        var original = scheduled ? "@fixture_bot Jeffrey, " + prompt : "@fixture_bot  ¿Iets leuks morgen?  ";
        var madrid = TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid");
        var now = new DateTimeOffset(2027, 1, 15, 7, 59, 55, madrid.GetUtcOffset(new DateTime(2027, 1, 15, 7, 59, 55)));
        var clock = new AssignmentClock(now);
        var revokeWhileRunning = facts == "agenda-assignment-revoked-before-delivery";
        var scheduledModelStarted = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var scheduledModelResult = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var routineArguments = JsonSerializer.Serialize(new { prompt, timeZone = "Europe/Madrid",
            schedule = new[] { new { days = Enumerable.Range(0, 7).ToArray(), atLocal = "08:00" } } });

        var offeredArguments = JsonSerializer.Serialize(new { title, date, time = "20:00" });
        var model = new ScriptedModel
        {
            ChatScript = (request, cancellationToken) =>
            {
                var modelName = request.GetProperty("model").GetString()!;
                var messages = request.GetProperty("messages").EnumerateArray().ToArray();
                var input = messages.First(message => message.GetProperty("role").GetString() == "user");
                var content = input.GetProperty("content").GetString()!;
                if (scheduled && !content.StartsWith('{'))
                {
                    content.Should().Contain(prompt);
                    if (revokeWhileRunning)
                    {
                        scheduledModelStarted.TrySetResult(modelName);
                        return scheduledModelResult.Task.WaitAsync(cancellationToken);
                    }
                    return Task.FromResult(ScriptedModel.Text(modelName, facts == "agenda-assignment-fallback" ? "Invented meeting at 10:00." : "calendar"));
                }
                using var data = JsonDocument.Parse(content);
                data.RootElement.GetProperty("text").GetString().Should().Be(original);
                data.RootElement.GetProperty("timeZone").GetString().Should().Be("Europe/Madrid");
                data.RootElement.GetProperty("language").GetString().Should().Be("es");
                data.RootElement.GetProperty("requester").GetString().Should().Be("Fixture owner");
                var names = request.GetProperty("tools").EnumerateArray()
                    .Select(tool => tool.GetProperty("function").GetProperty("name").GetString()).ToArray();
                names.Should().Contain(TelegramToolNames.OfferPlan).And.NotContain(ToolNames.RecallHomeReference);
                if (facts == "named-coordinator") return Task.FromResult(ScriptedModel.Text(modelName, "Synthetic answer."));
                if (scheduled)
                {
                    names.Should().Contain(TelegramToolNames.OfferAgendaAssignment);
                    var reply = messages.Any(message => message.GetProperty("role").GetString() == "tool")
                        ? ScriptedModel.Text(modelName, "Ready for review.")
                        : ScriptedModel.ToolCalls(modelName, [(TelegramToolNames.OfferAgendaAssignment, routineArguments)]);
                    return Task.FromResult(reply);
                }
                var outputs = messages.Where(message => message.GetProperty("role").GetString() == "tool").ToArray();
                if ((facts is "available" or "withdrawn") && outputs.Length == 0)
                    return Task.FromResult(ScriptedModel.ToolCalls(modelName, [(ToolNames.RecallRememberedFacts,
                        """{"query":"comida deportes"}""")]));
                if (facts is "available" or "withdrawn")
                    outputs[0].GetProperty("content").ToString().Should().Contain("anacardo, pistacho, avellana y nuez")
                        .And.Contain("Julia").And.NotContain("Hidden preference").And.NotContain("Other family");
                if (outputs.Length == (facts is "available" or "withdrawn" ? 1 : 0))
                    return Task.FromResult(ScriptedModel.ToolCalls(modelName, [(TelegramToolNames.OfferPlan, offeredArguments)]));
                return Task.FromResult(ScriptedModel.Text(modelName, "I already created it."));
            },
        };
        await using var trip = await CoordinationTrip.StartAsync(database, model, new()
        {
            ["Telegram:ApplicationBaseUrl"] = "https://fixture.invalid",
            ["Telegram:ShoppingConfirmationEnabled"] = "true",
            ["Platform:Triggers:TickInterval"] = "00:00:00.250",
        }, services =>
        {
            if (scheduled) services.Replace(ServiceDescriptor.Singleton<TimeProvider>(clock));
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
        if (facts == "named-coordinator" || scheduled)
        {
            using var renamed = await trip.Member.PutAsJsonAsync("/api/agents/owl/name", new { displayName = "Jeffrey" }, ct);
            renamed.IsSuccessStatusCode.Should().BeTrue(await renamed.Content.ReadAsStringAsync(ct));
        }
        var (person, user) = await MemberAsync(trip.CoreConnection, family, ct);
        if (scheduled)
        {
            var day = DateOnly.FromDateTime(now.DateTime);
            using var calendar = await trip.Member.PostAsJsonAsync("/api/events",
                new { familyId = family, title = "Synthetic Agenda appointment", date = day, endDate = day }, ct);
            calendar.EnsureSuccessStatusCode();
        }
        var allergy = Guid.NewGuid();
        if (facts is "available" or "withdrawn") await RememberFixtureFactsAsync(trip.CoreConnection, family, user, allergy, ct);

        DateTime UtcNow() => scheduled ? clock.GetUtcNow().UtcDateTime : DateTime.UtcNow;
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
                State = "Verified", ManagerUserId = user, EvidenceEpoch = epoch, AttestedAtUtc = UtcNow(),
                CreatedAtUtc = UtcNow(), AttestedBindingIdsJson = JsonSerializer.Serialize(new[] { binding }),
                FamilyActionAuthorizerUserId = user, FamilyActionConsentGeneration = 1, FamilyActionConsentRevision = 1,
                FamilyActionDisclosureRevision = TelegramShoppingAuthority.CurrentFamilyActionDisclosure,
            });
            db.Set<TelegramIdentityBindingRecord>().Add(new()
            {
                Id = binding, PairingId = pairing, FamilyId = family, UserId = user, PersonId = person,
                BotId = Bot, TelegramUserId = Sender, ProvedAtUtc = UtcNow(),
            });
            var disclosure = await scope.ServiceProvider.GetRequiredService<TelegramReadDisclosurePolicy>().ReadAsync(ct);
            db.Set<TelegramReadGrantRecord>().Add(new()
            {
                Id = Guid.NewGuid(), PairingId = pairing, FamilyId = family, AuthorizerUserId = user,
                PairingGeneration = 1, CapabilitiesJson = scheduled ? TelegramSharedAgenda.Capabilities : """["Agenda", "Lists", "Tasks", "Areas"]""", ResourceIdsJson = """["*"]""",
                ReadTimeZone = "Europe/Madrid", AllowInference = true, DisclosedRouteRevision = disclosure.Revision,
                CreatedAtUtc = UtcNow().AddMinutes(-1), ExpiresAtUtc = scheduled ? null : UtcNow().AddDays(3),
            });
            await db.SaveChangesAsync(ct);
        }

        await trip.StartHostAsync();
        var offer = await ReplyAsync(1, Sender, original);
        if (scheduled)
        {
            offer!.Value.Text.Should().Contain("Jeffrey").And.Contain("08:00").And.Contain(prompt);
            var button = chat.Buttons.Should().ContainSingle().Subject.CallbackData!;
            button.Should().StartWith("ra:");
            var assignment = Guid.ParseExact(button[3..35], "N");
            (await trip.CountAsync("SELECT count(*) FROM platform.work_triggers WHERE state = 'enabled'")).Should().Be(0);
            clock.Now = now.AddSeconds(4);
            var confirmation = TelegramFamilyInteraction.ConfirmAgendaAssignment;
            (await ReplyAsync(2, Sender + 1, confirmation, offer.Value.Id, assignment, button)).Should().BeNull();
            (await ReplyAsync(3, Sender, confirmation, offer.Value.Id, assignment, button))!.Value.Text.Should().Contain("Encargo confirmado");
            (await trip.CountAsync("SELECT count(*) FROM platform.work_triggers WHERE state = 'enabled'")).Should().Be(1);
            if (facts == "agenda-assignment-revoked" || revokeWhileRunning)
            {
                if (revokeWhileRunning) clock.Now = now.AddSeconds(10);
                var modelName = revokeWhileRunning ? await scheduledModelStarted.Task.WaitAsync(ct) : null;
                await using var revokedScope = trip.CoreServices.CreateAsyncScope();
                var db = revokedScope.ServiceProvider.GetRequiredService<DomusMindDbContext>();
                var grant = await db.Set<TelegramReadGrantRecord>().SingleAsync(row => row.FamilyId == family, ct);
                grant.RevokedAtUtc = clock.GetUtcNow().UtcDateTime;
                await db.SaveChangesAsync(ct);
                if (modelName is not null)
                    scheduledModelResult.SetResult(ScriptedModel.Text(modelName, "calendar"));
                clock.Now = now.AddSeconds(10);
                while (await trip.CountAsync("SELECT count(*) FROM platform.work_triggers WHERE state = 'paused'") == 0)
                    await Task.Delay(100, ct);
                chat.Last.Text.Should().NotContain("Synthetic Agenda appointment");
                (await trip.CountAsync("SELECT count(*) FROM platform.trigger_occurrences WHERE delivery = 'delivered'")).Should().Be(0);
                return;
            }

            clock.Now = now.AddSeconds(10);
            while (await trip.CountAsync("SELECT count(*) FROM platform.trigger_occurrences WHERE delivery = 'delivered'") == 0)
                await Task.Delay(100, ct);
            chat.Last.Text.Should().Contain("Jeffrey").And.Contain("Synthetic Agenda appointment");
            if (facts == "agenda-assignment-fallback")
                chat.Last.Text.Should().NotContain("Invented meeting").And.NotContain("Chiste");
            else
                chat.Last.Text.Should().Contain("Chiste");

            clock.Now = now.AddSeconds(14);
            (await ReplyAsync(4, Sender, confirmation, offer.Value.Id, assignment, button))!.Value.Text.Should().Contain("ya se confirmó");
            (await trip.CountAsync("SELECT count(*) FROM platform.work_triggers WHERE state = 'enabled'")).Should().Be(1);
            (await trip.CountAsync("SELECT count(*) FROM platform.trigger_occurrences")).Should().Be(1);
            return;
        }
        if (facts == "named-coordinator")
        {
            offer!.Value.Text.Should().StartWith("Jeffrey").And.Contain("Synthetic answer.");
            (await trip.CountAsync("SELECT count(*) FROM platform.work_items WHERE kind = 'telegram-conversation' AND agent = 'owl'"))
                .Should().Be(1);
            return;
        }
        if (facts == "withdrawn")
        {
            offer!.Value.Text.Should().BeEmpty();
            (await trip.CountAsync("SELECT count(*) FROM calendar.calendar_events")).Should().Be(0);
            return;
        }
        offer!.Value.Text.Should().Contain($"«{title}»").And.Contain("20:00").And.NotContain("I already created it");
        if (facts == "available")
            offer.Value.Text.Should().Contain("anacardo, pistacho, avellana y nuez").And.Contain("Julia")
                .And.NotContain("Hidden preference").And.NotContain("Other family");
        var token = chat.Buttons.First().CallbackData!;
        var origin = Guid.ParseExact(token[3..35], "N");
        (await trip.CountAsync("SELECT count(*) FROM calendar.calendar_events")).Should().Be(0);
        (await ReplyAsync(2, Sender + 1, "accept", offer.Value.Id, origin)).Should().BeNull();
        if (facts == "grant-revoked")
        {
            await using var revokedScope = trip.CoreServices.CreateAsyncScope();
            var db = revokedScope.ServiceProvider.GetRequiredService<DomusMindDbContext>();
            var grant = await db.Set<TelegramReadGrantRecord>().SingleAsync(row => row.FamilyId == family, ct);
            grant.RevokedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
            (await ReplyAsync(3, Sender, "accept", offer.Value.Id, origin))!.Value.Text.Should().NotContain("He añadido");
            (await trip.CountAsync("SELECT count(*) FROM calendar.calendar_events")).Should().Be(0);
            return;
        }
        (await ReplyAsync(3, Sender, "accept", offer.Value.Id, origin))!.Value.Text.Should().Contain(title);
        (await ReplyAsync(4, Sender, "accept", offer.Value.Id, origin)).Should().BeNull();
        (await trip.CountAsync("SELECT count(*) FROM calendar.calendar_events")).Should().Be(1);
        (await trip.CountAsync($$"""
            SELECT count(*) FROM platform.work_items WHERE kind = 'telegram-conversation'
              AND status = 'completed' AND payload ? 'reference' AND payload->>'familyId' = '{{family:D}}'
              AND NOT payload ? 'text' AND outcome = '{}'::jsonb
            """)).Should().Be(1);

        async Task<(long Id, string Text)?> ReplyAsync(long update, long sender, string text, long? reply = null, Guid? origin = null, string? button = null)
        {
            await using var scope = trip.CoreServices.CreateAsyncScope();
            var services = scope.ServiceProvider;
            var message = new TelegramOriginalText(Group, sender, 100 + update, UtcNow(),
                text, null, reply is null, StartsWithBotMention: reply is null, ReplyToBotMessageId: reply, CallbackOrigin: origin);
            IReadOnlyList<TelegramIngressUpdate> updates = button is null ? [new TelegramIngressUpdate(update, null, message)] : TelegramMentionFilter.Normalize(
                [JsonSerializer.SerializeToElement(new
                {
                    update_id = update,
                    callback_query = new
                    {
                        id = update.ToString(),
                        from = new { id = sender, is_bot = false },
                        data = button,
                        message = new
                        {
                            message_id = reply!.Value, date = new DateTimeOffset(UtcNow()).ToUnixTimeSeconds(),
                            from = new { id = Bot, is_bot = true },
                            chat = new { id = Group, type = "supergroup" },
                        },
                    },
                })], Identity);
            await services.GetRequiredService<TelegramUpdateProcessor>().ProcessAsync(Identity, process.Id, epoch, updates, ct);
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
            if (update == 1 && facts == "withdrawn")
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

    private sealed class AssignmentClock(DateTimeOffset now) : TimeProvider
    {
        private long ticks = now.UtcTicks;

        public DateTimeOffset Now { set => Interlocked.Exchange(ref ticks, value.UtcTicks); }

        public override DateTimeOffset GetUtcNow() => new(Interlocked.Read(ref ticks), TimeSpan.Zero);
    }

    private sealed class TestTelegram : ITelegramBotApi, ITelegramMessages
    {
        public (long Id, string Text) Last { get; private set; } = (700, "");
        public IReadOnlyList<TelegramInlineButton> Buttons { get; private set; } = [];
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
            IReadOnlyList<TelegramInlineButton> buttons, CancellationToken ct)
        {
            Buttons = buttons;
            return SendPlainAsync(chatId, text, replyToMessageId, ct);
        }
        public Task<TelegramSendResult> SendPlainAsync(long chatId, string text, long? replyToMessageId, CancellationToken ct)
        {
            chatId.Should().Be(Group);
            Last = (Last.Id + 1, text);
            return Task.FromResult(new TelegramSendResult("Confirmed", "", Last.Id));
        }
    }
}
