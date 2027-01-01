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
    [InlineData("conversation-memory")]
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
        var memory = facts == "conversation-memory";
        if (memory) chat.MemberCount = 3;
        const string secondRequest = "@fixture_bot apunta el ensayo de violín de mañana";
        var liveUrl = memory ? Environment.GetEnvironmentVariable("DOMUSMIND_TELEGRAM_LIVE_MODEL_URL") : null;
        var liveModel = !string.IsNullOrEmpty(liveUrl);
        using var localModel = new HttpClient { Timeout = TimeSpan.FromSeconds(24) };
        if (liveModel)
        {
            localModel.BaseAddress = new(liveUrl!);
            localModel.DefaultRequestHeaders.Authorization = new("Bearer",
                Environment.GetEnvironmentVariable("DOMUSMIND_TELEGRAM_LIVE_MODEL_TOKEN"));
        }
        const string title = "Synthetic plan";
        var scheduled = facts.StartsWith("agenda-assignment", StringComparison.Ordinal);
        const string prompt = "Todos los días a las 8, resume la Agenda del grupo por persona y añade un chiste.";
        var original = memory ? "@fixture_bot apunta que mañana es fin de año y vamos a cenar todos en Aldeaclara" : scheduled ? "@fixture_bot Jeffrey, " + prompt : "@fixture_bot  ¿Iets leuks morgen?  ";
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
                if (memory)
                {
                    request.GetProperty("temperature").GetDouble().Should().Be(0);
                    if (liveModel) return ForwardAsync(request, modelName, cancellationToken);
                    var current = data.RootElement.GetProperty("text").GetString();
                    if (request.TryGetProperty("response_format", out var responseFormat))
                    {
                        if (responseFormat.GetProperty("json_schema").GetProperty("name").GetString() == "telegram_group_plan")
                        {
                            current.Should().Be("@fixture_bot apúntalo");
                            data.RootElement.TryGetProperty("recentExchange", out _).Should().BeFalse();
                            var group = data.RootElement.GetProperty("recentGroupMessages");
                            group.GetArrayLength().Should().BeInRange(98, 100);
                            group.GetRawText().Should().Contain("GROUP-CONTEXT-SENTINEL").And.NotContain("OLDEST-MESSAGE-SENTINEL");
                            return Task.FromResult(ScriptedModel.Text(modelName,
                                JsonSerializer.Serialize(new { kind = "plan", title = "Cena en Toledo", date, time = "19:00", participants = new[] { "Ana", "Fixture owner" }, question = (string?)null })));
                        }
                        var openOffers = data.RootElement.GetProperty("openOffers");
                        if (current == "@fixture_bot apúntalo") openOffers.EnumerateArray().Should().BeEmpty();
                        var source = current == "@fixture_bot apúntalo" ? "group"
                            : current == "@fixture_bot no, a las 22:00" ? "exchange" : "current";
                        return Task.FromResult(ScriptedModel.Text(modelName, JsonSerializer.Serialize(new { source, limit = 100 })));
                    }
                    var history = data.RootElement.GetProperty("recentExchange").EnumerateArray().ToArray();
                    var outputsNow = messages.Where(message => message.GetProperty("role").GetString() == "tool").ToArray();
                    if (current == original || current == secondRequest)
                    {
                        history.Should().BeEmpty();
                        return Task.FromResult(outputsNow.Length == 0
                            ? ScriptedModel.ToolCalls(modelName, [(TelegramToolNames.AskClarification,
                                JsonSerializer.Serialize(new { question = current == original ? "¿A qué hora en **Aldeaclara**?" : "¿A qué hora es el ensayo?" }))])
                            : ScriptedModel.Text(modelName, "Una pregunta pendiente."));
                    }
                    if (current == "21:30, si")
                    {
                        history.Should().ContainSingle();
                        history[0].GetProperty("Request").GetString().Should().Be(original);
                        history[0].GetProperty("Answer").GetString().Should().Contain("¿A qué hora en Aldeaclara?");
                        history[0].GetProperty("RepliedTo").GetBoolean().Should().BeTrue();
                    }
                    if (current == "20:15")
                    {
                        history.Should().ContainSingle();
                        history[0].GetProperty("Request").GetString().Should().Be(secondRequest);
                    }
                    if (current == "@fixture_bot no, a las 22:00")
                        history.Should().Contain(turn => turn.GetProperty("OfferState").GetString() == "open"
                            && turn.GetProperty("Answer").GetString()!.Contains("21:30"));
                    current.Should().NotBe("@fixture_bot apúntalo", "the structured decision must resolve the plan using recent messages");
                    if (current is "@fixture_bot no, a las 22:00" or "@fixture_bot ¿qué hora es?")
                        request.GetProperty("tools").EnumerateArray().Should().NotContain(tool =>
                            tool.GetProperty("function").GetProperty("name").GetString() == TelegramToolNames.ReadRecentMessages);
                    if (current == "@fixture_bot ¿qué hora es?")
                        return Task.FromResult(ScriptedModel.Text(modelName, "Son las 18:00."));
                    var next = JsonSerializer.Serialize(new
                    {
                        title = current == "20:15" ? "Ensayo de violín" : "Cena en Aldeaclara",
                        date, time = current == "21:30, si" ? "21:30" : current == "20:15" ? "20:15"
                            : current == "@fixture_bot no, a las 22:00" ? "22:00" : "19:00",
                        replacesPendingPlan = current == "@fixture_bot no, a las 22:00"
                            ? history.Last().GetProperty("PendingPlanReference").GetGuid() : (Guid?)null,
                    });
                    return Task.FromResult(outputsNow.Length == 0
                        ? ScriptedModel.ToolCalls(modelName, [(TelegramToolNames.OfferPlan, next)])
                        : ScriptedModel.Text(modelName, "Propuesta lista."));
                }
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
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(memory ? 220 : 75));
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
        if (facts == "named-coordinator" || scheduled || memory)
        {
            using var renamed = await trip.Member.PutAsJsonAsync("/api/agents/owl/name", new { displayName = "Jeffrey" }, ct);
            renamed.IsSuccessStatusCode.Should().BeTrue(await renamed.Content.ReadAsStringAsync(ct));
        }
        var (person, user) = await MemberAsync(trip.CoreConnection, family, ct);
        Guid? secondPerson = null;
        Guid? secondAccount = null;
        if (memory)
        {
            using var invite = await trip.Member.PostAsJsonAsync($"/api/families/{family}/members/invite",
                new { name = "Ana", role = "adult", isManager = false, username = "ana@fixture.invalid", temporaryPassword = "Fixture-only-2026!" }, ct);
            invite.EnsureSuccessStatusCode();
            secondPerson = (await invite.Content.ReadFromJsonAsync<JsonElement>(ct)).GetProperty("memberId").GetGuid();
            (_, secondAccount) = await MemberAsync(trip.CoreConnection, family, ct, secondPerson);
        }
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
            var additionalBinding = Guid.NewGuid();
            db.Set<TelegramPairingRecord>().Add(new()
            {
                Id = pairing, FamilyId = family, BotId = Bot, BotUsername = Identity.Username, ChatId = Group,
                State = "Verified", ManagerUserId = user, EvidenceEpoch = epoch, AttestedAtUtc = UtcNow(),
                CreatedAtUtc = UtcNow(),
                AttestedBindingIdsJson = JsonSerializer.Serialize(memory ? [binding, additionalBinding] : new[] { binding }),
                FamilyActionAuthorizerUserId = user, FamilyActionConsentGeneration = 1, FamilyActionConsentRevision = 1,
                FamilyActionDisclosureRevision = TelegramShoppingAuthority.CurrentFamilyActionDisclosure,
            });
            db.Set<TelegramIdentityBindingRecord>().Add(new()
            {
                Id = binding, PairingId = pairing, FamilyId = family, UserId = user, PersonId = person,
                BotId = Bot, TelegramUserId = Sender, ProvedAtUtc = UtcNow(),
            });
            if (memory)
            {
                db.Set<TelegramIdentityBindingRecord>().Add(new()
                {
                    Id = additionalBinding, PairingId = pairing, FamilyId = family, UserId = secondAccount!.Value, PersonId = secondPerson!.Value,
                    BotId = Bot, TelegramUserId = Sender + 1, ProvedAtUtc = UtcNow(),
                });
            }
            var disclosure = await scope.ServiceProvider.GetRequiredService<TelegramReadDisclosurePolicy>().ReadAsync(ct);
            db.Set<TelegramReadGrantRecord>().Add(new()
            {
                Id = Guid.NewGuid(), PairingId = pairing, FamilyId = family, AuthorizerUserId = user,
                PairingGeneration = 1, CapabilitiesJson = scheduled ? TelegramSharedAgenda.Capabilities : """["Agenda", "Lists", "Tasks", "Areas"]""",
                ReadTimeZone = "Europe/Madrid", AllowInference = true, DisclosedRouteRevision = disclosure.Revision,
                CreatedAtUtc = UtcNow().AddMinutes(-1),
            });
            await db.SaveChangesAsync(ct);
        }

        await trip.StartHostAsync();
        var offer = await ReplyAsync(1, Sender, original);
        if (memory)
        {
            offer!.Value.Text.Should().StartWith("Jeffrey").And.Contain("?");
            chat.ForceReplyTo.Should().Be(1010);
            if (!liveModel) offer.Value.Text.Should().Contain("¿A qué hora en Aldeaclara?").And.NotContain("**");
            await using (var restarted = trip.CoreServices.CreateAsyncScope())
            {
                var db = restarted.ServiceProvider.GetRequiredService<DomusMindDbContext>();
                await db.Set<TelegramStreamRecord>().Where(x => x.BotId == Bot)
                    .ExecuteUpdateAsync(set => set.SetProperty(x => x.LeaseExpiresAtUtc, UtcNow().AddSeconds(-1)), ct);
                var stream = await restarted.ServiceProvider.GetRequiredService<TelegramStreamStore>().AcquireAsync(Bot, process.Id, ct);
                stream!.Epoch.Should().BeGreaterThan(epoch);
                epoch = stream.Epoch;
            }
            var secondQuestion = await ReplyAsync(2, Sender + 1, secondRequest);
            secondQuestion!.Value.Text.Should().Contain("?").And.NotContain("Aldeaclara");
            chat.ForceReplyTo.Should().Be(1020);
            var clarified = await ReplyAsync(3, Sender, "21:30, si", offer.Value.Id);
            clarified!.Value.Text.Should().Contain("Aldeaclara").And.Contain("21:30");
            var oldButton = chat.Buttons[0].CallbackData!;
            var secondOffer = await ReplyAsync(4, Sender + 1, "20:15", secondQuestion.Value.Id);
            secondOffer!.Value.Text.Should().Contain("20:15").And.ContainEquivalentOf("ensayo").And.NotContain("Aldeaclara");
            var corrected = await ReplyAsync(5, Sender, "@fixture_bot no, a las 22:00");
            corrected!.Value.Text.Should().Contain("Aldeaclara").And.Contain("22:00");
            var correctedButton = chat.Buttons[0].CallbackData!;
            (await ReplyAsync(6, Sender, "accept", clarified.Value.Id, button: oldButton)).Should().BeNull();
            (await ReplyAsync(7, Sender + 1, "accept", corrected.Value.Id, button: correctedButton)).Should().BeNull();
            (await ReplyAsync(8, Sender, "accept", corrected.Value.Id, button: correctedButton))!.Value.Text.Should().Contain("22:00");
            (await ReplyAsync(9, Sender, "accept", corrected.Value.Id, button: correctedButton)).Should().BeNull();
            (await trip.CountAsync("SELECT count(*) FROM calendar.calendar_events")).Should().Be(1);

            var beforeOrdinary = await trip.CountAsync("SELECT count(*) FROM platform.work_items");
            var historyBeforeOrdinary = await trip.CountAsync("SELECT count(*) FROM telegram_conversation_history");
            await using (var scope = trip.CoreServices.CreateAsyncScope())
            {
                var store = scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>();
                var old = Enumerable.Range(10, 100).Select(update => Ordinary(update,
                    update == 10 ? "OLDEST-MESSAGE-SENTINEL" : $"Mensaje ordinario {update}")).ToArray();
                await store.ProcessAsync(Identity, process.Id, epoch, old, ct);
                await store.ProcessAsync(Identity, process.Id, epoch,
                    [Ordinary(110, "Ana y yo quedamos mañana a las 19:00 para cenar en Toledo. GROUP-CONTEXT-SENTINEL")], ct);
            }
            (await trip.CountAsync("SELECT count(*) FROM telegram_recent_messages")).Should().Be(100);
            (await trip.CountAsync("SELECT count(*) FROM platform.work_items")).Should().Be(beforeOrdinary);
            (await trip.CountAsync("SELECT count(*) FROM telegram_conversation_history")).Should().Be(historyBeforeOrdinary);
            var lookedBack = await ReplyAsync(111, Sender, "@fixture_bot apúntalo");
            lookedBack!.Value.Text.Should().Contain("19:00").And.Contain("Toledo").And.Contain("Consulté los mensajes recientes.");
            if (!liveModel) lookedBack.Value.Text.Should().Contain("Ana").And.Contain("Fixture owner");
            chat.Buttons.Should().Contain(button => button.CallbackData != null && button.CallbackData.StartsWith("fa:"));
            await using (var scope = trip.CoreServices.CreateAsyncScope())
            {
                var store = scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>();
                await store.ProcessAsync(Identity, process.Id, epoch, [Ordinary(112, "Gracias, quedó claro.")], ct);
            }
            var otherTopic = await ReplyAsync(113, Sender, "@fixture_bot ¿qué hora es?");
            otherTopic!.Value.Text.Should().NotContain("Aldeaclara").And.NotContain("Consulté los mensajes recientes.");
            if (!liveModel) otherTopic.Value.Text.Should().Contain("18:00");
            chat.Buttons.Should().BeEmpty();
            (await trip.CountAsync("SELECT count(*) FROM calendar.calendar_events")).Should().Be(1);
            await using (var scope = trip.CoreServices.CreateAsyncScope())
            {
                var store = scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>();
                await store.ProcessAsync(Identity, process.Id, epoch, [new(114, Group, null), Ordinary(115, "paused")], ct);
            }
            (await trip.CountAsync("SELECT count(*) FROM telegram_recent_messages")).Should().Be(0);
            return;
        }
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

        TelegramIngressUpdate Ordinary(long update, string text) => new(update, null, null,
            OrdinaryText: new(Group, Sender, 1000 + update * 10, UtcNow(), text, null, false));

        async Task<HttpResponseMessage> ForwardAsync(JsonElement request, string modelName, CancellationToken token)
        {
            var body = System.Text.Json.Nodes.JsonNode.Parse(request.GetRawText())!.AsObject();
            body["model"] = "qwen38";
            body["chat_template_kwargs"] = new System.Text.Json.Nodes.JsonObject { ["enable_thinking"] = false };
            var start = System.Diagnostics.Stopwatch.StartNew();
            using var downstream = await localModel.PostAsJsonAsync("chat/completions", body, token);
            downstream.EnsureSuccessStatusCode();
            var response = (await downstream.Content.ReadFromJsonAsync<System.Text.Json.Nodes.JsonObject>(token))!;
            response["model"] = modelName;
            var calls = response["choices"]?[0]?["message"]?["tool_calls"]?.AsArray();
            var tools = calls is null ? "answer" : string.Join(", ", calls.Select(call => call?["function"]?["name"]?.GetValue<string>()));
            Console.WriteLine($"qwen38 model call: {start.Elapsed.TotalSeconds:F2}s ({tools})");
            return new(System.Net.HttpStatusCode.OK) { Content = JsonContent.Create(response) };
        }

        async Task<(long Id, string Text)?> ReplyAsync(long update, long sender, string text, long? reply = null, Guid? origin = null, string? button = null)
        {
            await using var scope = trip.CoreServices.CreateAsyncScope();
            var services = scope.ServiceProvider;
            var messageId = memory ? 1000 + update * 10 : 100 + update;
            if (memory) chat.Observe(messageId);
            var message = new TelegramOriginalText(Group, sender, messageId, UtcNow(),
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
            if (memory)
                await services.GetRequiredService<TelegramStreamStore>().RenewAsync(Bot, process.Id, epoch, ct);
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
            var beforeDelivery = chat.Last.Id;
            await services.GetRequiredService<TelegramResultDelivery>().DeliverAsync(id.Value, ct);
            return chat.Last.Id == beforeDelivery ? (beforeDelivery, "") : chat.Last;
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

    private static async Task<(Guid Person, Guid User)> MemberAsync(string connection, Guid family, CancellationToken ct, Guid? person = null)
    {
        await using var connect = new NpgsqlConnection(connection);
        await connect.OpenAsync(ct);
        await using var command = new NpgsqlCommand("SELECT id, auth_user_id FROM family.family_members WHERE family_id = @family AND (@person IS NULL OR id = @person)", connect);
        command.Parameters.AddWithValue("family", family);
        command.Parameters.AddWithValue("person", NpgsqlTypes.NpgsqlDbType.Uuid, (object?)person ?? DBNull.Value);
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
        private long observed;
        public void Observe(long message) => observed = Math.Max(observed, message);
        public (long Id, string Text) Last { get; private set; } = (700, "");
        public IReadOnlyList<TelegramInlineButton> Buttons { get; private set; } = [];
        public long? ForceReplyTo { get; private set; }
        public Task<TelegramSendResult> SendInteractiveAsync(long chatId, string text, long? replyToMessageId,
            IReadOnlyList<TelegramInlineButton>? buttons, IReadOnlyList<TelegramBoldSpan> bold, bool forceReply, CancellationToken ct)
        {
            ForceReplyTo = forceReply ? replyToMessageId : null;
            Buttons = buttons ?? [];
            return SendPlainAsync(chatId, text, replyToMessageId, ct);
        }

        public bool Enabled => true;
        public Task<TelegramBotIdentity> GetMeAsync(CancellationToken ct) => Task.FromResult(Identity);
        public Task<TelegramChatIdentity> GetChatAsync(long chatId, CancellationToken ct) =>
            Task.FromResult(new TelegramChatIdentity(chatId, "supergroup", "Fixture", false, false, false));
        public int MemberCount { get; set; } = 2;
        public Task<int> GetMemberCountAsync(long chatId, CancellationToken ct) => Task.FromResult(MemberCount);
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
            Last = (Math.Max(Last.Id, observed) + 1, text);
            return Task.FromResult(new TelegramSendResult("Confirmed", "", Last.Id));
        }
    }
}
