using DomusMind.Agents.Contracts;
using DomusMind.Infrastructure.Tests.Documents;
using System.Data.Common;
using System.Text.Json;
using System.Text.RegularExpressions;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Infrastructure.Events;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using DomusMind.Modules.Platform.Contracts;

using static DomusMind.Infrastructure.Tests.Telegram.TelegramFamilyActionsPostgreSqlTests;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramShoppingPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Outstanding_shopping_offer_cannot_be_confirmed_while_agents_are_stopped()
    {
        var gate = new ShoppingDecisionGate();
        var model = new TelegramFixtureConversation();
        await using var scenario = await AgentShoppingAsync(model, configure: services =>
            services.AddSingleton<IHouseholdProposalAdmission>(gate));
        var h = scenario.Answers;
        var list = await scenario.AddList("Compra", "shopping");
        await OfferMilkAsync(scenario, model, 100);

        gate.IsOpen = false;
        Assert.Contains("no se ha aplicado", await ButtonReply(h, 101, "Añadir productos"));
        Assert.Empty(await scenario.Items(list));
        Assert.Equal("Cancelado.", await ButtonReply(h, 102, "Cancelar"));
        gate.IsOpen = true;
        await h.Process([Press(h.Fixture, 103, "Añadir productos")]);
        await using var db = h.Fixture.Open();
        Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(row => row.UpdateId == 103));
        Assert.Empty(await scenario.Items(list));
    }

    private static async Task<ShoppingScenario> AgentShoppingAsync(TelegramFixtureConversation model,
        IInterceptor? fault = null, Action<IServiceCollection>? configure = null)
    {
        var scenario = await ShoppingScenario.CreateAsync(fault, configure: services =>
        {
            model.Register(services);
            services.AddScoped<TelegramFamilyActionPlanning>();
            configure?.Invoke(services);
        }, enableLegacyApproval: false, inference: true);
        await SetConsent(scenario.Answers.Fixture, true);
        return scenario;
    }

    private static Task<string> OfferMilkAsync(ShoppingScenario scenario, TelegramFixtureConversation model, long update, string list = "Compra")
    {
        model.OfferShopping(scenario.Answers.Fixture, "add", list, [new { name = "leche" }]);
        return Reply(scenario.Answers, "@fixture_bot Synthetic request", update);
    }

    private sealed class ShoppingDecisionGate : IHouseholdProposalAdmission
    {
        public bool IsOpen { get; set; } = true;
        public Task<bool> IsOpenAsync(Guid householdId, CancellationToken cancellationToken) => Task.FromResult(IsOpen);
        public Task<bool> LockDecisionAsync(Guid householdId, DbTransaction transaction, CancellationToken cancellationToken)
        {
            Assert.NotNull(transaction.Connection);
            return Task.FromResult(IsOpen);
        }
    }

    [TelegramPostgreSqlFact]
    public async Task ExactlyOneItemEvenWithOtherPersonDoubleConfirmationAndUncertainReceipt()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await ShoppingScenario.CreateAsync(configure: services =>
        {
            model.Register(services);
            services.AddScoped<TelegramFamilyActionPlanning>();
        }, inference: true);
        var h = scenario.Answers;
        var f = h.Fixture;
        await scenario.AddList("Private list", "shopping", privateList: true);
        var selected = await scenario.AddList("Shared weekly list", "shopping");
        var other = await scenario.AddList("Shared breakfast list", "shopping");
        model.Script = async (input, ct) =>
        {
            await using var scope = f.Services.CreateAsyncScope();
            var tools = scope.ServiceProvider.GetRequiredService<ITelegramConversationTools>();
            var result = await tools.InvokeAsync(input.Scope, TelegramToolNames.OfferShopping,
                JsonSerializer.SerializeToElement(new { operation = "add", list = "Shared weekly list", items = new[] { new { name = "Milk" } } }), ct);
            Assert.NotNull(result?.Evidence);
            return new("Synthetic offer", [], [result!.Evidence!]);
        };

        var proposal = await h.Mention("@fixture_bot Synthetic request", 101);
        Assert.True(await h.Produce(proposal));
        await h.Deliver(proposal);
        var prompt = Assert.Single(f.Messages.Sent).Text;
        Assert.Contains("Shared weekly list", prompt);
        Assert.Contains("Milk", prompt);
        Assert.DoesNotContain("Private list", prompt);
        Assert.DoesNotContain("Shared breakfast list", prompt);
        Assert.Empty(await scenario.Items(selected));

        var label = f.Messages.Keyboards.Last().Buttons.First().Text;
        var unauthorized = TelegramFamilyActionsPostgreSqlTests.Press(f, 102, label, sender: TelegramDatabaseFixture.HumanId + 1);
        await h.Process([unauthorized]);
        await using (var db = f.Open())
            Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(row => row.UpdateId == 102));

        var confirmation = TelegramFamilyActionsPostgreSqlTests.Press(f, 103, label);
        var first = await TelegramFamilyActionsPostgreSqlTests.Accept(h, confirmation, 103);
        Assert.True(await h.Produce(first));
        Assert.Equal("Milk", Assert.Single(await scenario.Items(selected)).Name.Value);
        Assert.False(Assert.Single(await scenario.Items(selected)).Checked);
        Assert.Empty(await scenario.Items(other));

        f.Messages.Result = new("Uncertain", "transport_unknown");
        await h.Deliver(first);
        var sends = f.Messages.Sent.Count;
        await h.Deliver(first);
        Assert.Equal(sends, f.Messages.Sent.Count);
        Assert.Equal("Uncertain", await scenario.State(first));
        await h.Process([confirmation, TelegramFamilyActionsPostgreSqlTests.Press(f, 104, label)]);
        Assert.Single(await scenario.Items(selected));
    }

    [TelegramPostgreSqlFact]
    public async Task ExpiryCancellationAndLostCommitNeverRepeatTheWrite()
    {
        var model = new TelegramFixtureConversation();
        var fault = new LoseCommittedShoppingAcknowledgement();
        await using var scenario = await AgentShoppingAsync(model, fault);
        var h = scenario.Answers;
        var f = h.Fixture;
        var list = await scenario.AddList("Compra", "shopping");

        await OfferMilkAsync(scenario, model, 100);
        Assert.Equal("Cancelado.", await ButtonReply(h, 101, "Cancelar"));
        await h.Process([Press(f, 102, "Añadir productos")]);
        Assert.Empty(await scenario.Items(list));

        await OfferMilkAsync(scenario, model, 103);
        var expired = Press(f, 104, "Añadir productos");
        for (var poll = 0; poll < 22; poll++)
        {
            f.Clock.Now = f.Clock.Now.AddSeconds(30);
            await h.Process([]);
            await using var scope = f.Services.CreateAsyncScope();
            Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<TelegramStreamStore>()
                .RenewAsync(TelegramDatabaseFixture.BotId, h.Lease.OwnerId, h.Lease.Epoch, default));
        }
        await h.Process([expired]);
        await using var db = f.Open();
        Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(row => row.UpdateId == 102 || row.UpdateId == 104));

        await OfferMilkAsync(scenario, model, 105);
        fault.Arm();
        Assert.Contains("Añadidos", await ButtonReply(h, 106, "Añadir productos"));
        Assert.True(fault.FaultOccurred);
        Assert.Contains("/lists/", Assert.Single(f.Messages.Keyboards.Last().Buttons).Url);
        await h.Process([Press(f, 107, "Añadir productos")]);
        Assert.Equal("leche", Assert.Single(await scenario.Items(list)).Name.Value);
    }

    [TelegramPostgreSqlFact]
    public async Task RevocationDuringLiveAuditAndChangedRosterStopWrites()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await AgentShoppingAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        var list = await scenario.AddList("Compra", "shopping");
        await OfferMilkAsync(scenario, model, 100);
        var confirm = await Accept(h, Press(f, 101, "Añadir productos"), 101);
        f.Bot.DuringCount = async () =>
        {
            f.Bot.DuringCount = null;
            await SetConsent(f, false);
        };
        Assert.False(await h.Produce(confirm));
        Assert.Empty(await scenario.Items(list));

        await SetConsent(f, true);
        await OfferMilkAsync(scenario, model, 102);
        var pending = await Accept(h, Press(f, 103, "Añadir productos"), 103);
        f.Bot.Count++;
        Assert.False(await h.Produce(pending));
        await h.Deliver(pending);
        Assert.Empty(await scenario.Items(list));
        Assert.Equal("Cancelled", await scenario.State(pending));
    }

    [TelegramPostgreSqlFact]
    public async Task AmbiguousListTitleIsRecheckedBeforeDeliveryAndArchivedListCannotBeMutated()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await AgentShoppingAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        var list = await scenario.AddList("Compra semanal", "shopping");
        await scenario.AddList("COMPRA SEMANAL", "shopping");
        model.OfferShopping(f, "add", "Compra semanal", [new { name = "leche" }]);
        var ambiguous = await h.Mention("@fixture_bot Synthetic request", 100);
        Assert.True(await h.Produce(ambiguous));
        await h.Deliver(ambiguous);
        var choice = Assert.Single(f.Messages.Keyboards.Last().Buttons, item => item.Text.EndsWith(". Compra semanal", StringComparison.Ordinal));
        var choiceId = await Accept(h, Press(f, 101, choice.Text), 101);
        Assert.True(await h.Produce(choiceId));
        await h.Deliver(choiceId);
        model.OfferShopping(f, "add", "Compra semanal", [new { name = "leche" }]);
        var second = await h.Mention("@fixture_bot Synthetic request", 102);
        Assert.True(await h.Produce(second));
        await using (var db = f.Open())
        {
            var id = ListId.From(list);
            var row = await db.Lists.SingleAsync(x => x.Id == id);
            row.Archive(f.Clock.Now.UtcDateTime);
            await db.SaveListsAsync();
        }
        var sends = f.Messages.Sent.Count;
        await h.Deliver(second);
        Assert.Equal(sends, f.Messages.Sent.Count);
        Assert.Equal("Cancelled", await scenario.State(second));
        Assert.Contains("cambió", await ButtonReply(h, 103, "Añadir productos"));
        Assert.Empty(await scenario.Items(list));
    }

    [TelegramPostgreSqlFact]
    public async Task FlagOffAndOrdinaryChatDoNotCreateShoppingProposals()
    {
        await using var scenario = await ShoppingScenario.CreateAsync(enableRuntime: false);
        var h = scenario.Answers;
        var list = await scenario.AddList("Compra", "shopping");
        await h.Process([scenario.Update("Synthetic ordinary message", 100, mention: false)]);
        var id = await h.Mention("@fixture_bot añade leche", 102);
        Assert.True(await h.Produce(id));
        await h.Deliver(id);
        Assert.Contains("no puedo interpretar", h.Fixture.Messages.Sent.Last().Text);
        Assert.DoesNotContain("/inbox", h.Fixture.Messages.Sent.Last().Text);
        await using var db = h.Fixture.Open();
        Assert.Empty(await db.Set<TelegramShoppingProposal>().ToListAsync());
        Assert.Empty(await scenario.Items(list));
        Assert.Equal(1, await db.Set<TelegramExecutionRecord>().CountAsync());
        Assert.Equal(0, h.Fixture.Assistant.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task ReceiverRecoveryKeepsManagerConsentButClosesOldProposalEpoch()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await AgentShoppingAsync(model);
        var old = scenario.Answers;
        var f = old.Fixture;
        var list = await scenario.AddList("Compra", "shopping");
        await OfferMilkAsync(scenario, model, 100);
        var stale = Press(f, 101, "Añadir productos");
        f.Clock.Now = f.Clock.Now.AddHours(6);
        await using var scope = f.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<TelegramStreamStore>();
        var lease = (await store.AcquireAsync(TelegramDatabaseFixture.BotId, f.Process.Id, default))!;
        Assert.True(lease.Epoch > old.Lease.Epoch);
        f.Stream.Snapshot = new(true, lease.Epoch);
        var recovered = new TelegramAnswerHarness(f, lease);
        await recovered.Process([]);
        await scope.ServiceProvider.GetRequiredService<TelegramReceiverRecovery>()
            .RevalidateAsync(TelegramDatabaseFixture.BotId, lease.OwnerId, lease.Epoch, default);
        var status = await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId));
        Assert.Equal("Verified", status.Pairing!.State);
        Assert.True(status.FamilyActions!.Enabled);
        await recovered.Process([stale]);
        await using var db = f.Open();
        Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(row => row.UpdateId == 101));
        Assert.Empty(await scenario.Items(list));
    }

    [TelegramPostgreSqlFact]
    public async Task OptInAndRevocationLeaveAgendaJobGrantAndOccurrenceUntouched()
    {
        await using var scenario = await ShoppingScenario.CreateAsync();
        var f = scenario.Answers.Fixture;
        await f.Send(new RevokeTelegramReadGrantCommand(f.FamilyId, f.ManagerId));
        var settings = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        var grant = await f.Send(new CreateTelegramReadGrantCommand(f.FamilyId, f.ManagerId, new(["Agenda"],
            true, [], "Europe/Madrid", 1, false, settings.Disclosures.Revision, true)));
        var job = await f.Send(new CreateTelegramPublicationCommand(f.FamilyId, f.ManagerId,
            new("Agenda familiar", grant.Id, true, [], "Europe/Madrid", "09:00", "22:00", "08:00")));
        await f.Send(new EnableTelegramPublicationCommand(f.FamilyId, f.ManagerId, job.Id,
            new(1, settings.Disclosures.Revision, true)));
        await using (var db = f.Open())
        {
            await db.Set<TelegramPublicationJobRecord>().Where(x => x.Id == job.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.LocalDateFence, new DateOnly(2026, 12, 22)));
        }
        var original = await Snapshot();
        await using (var db = f.Open())
        {
            // Rolling core back needs the Documents tables in public again, then they return.
            await db.Docs().GetService<IMigrator>().MigrateAsync("0");
            await db.GetService<IMigrator>().MigrateAsync("20261222000359_ObserveAdmittedDocumentIndexes");
            await db.Database.MigrateAsync();
            await db.Docs().Database.MigrateAsync();
        }
        Assert.Equal(original, await Snapshot());
        await scenario.SetConsent(false);
        f.Bot.Count++;
        var rejected = await Assert.ThrowsAsync<TelegramOperationException>(() => scenario.SetConsent(true));
        Assert.Equal("audience_unverified", rejected.Code);
        Assert.Equal(original, await Snapshot());
        f.Bot.Count--;
        await scenario.SetConsent(true);
        Assert.Equal(original, await Snapshot());

        async Task<(long PairingGeneration, string PairingState, long JobRevision, string JobState,
            DateOnly? Occurrence, long GrantRevision, DateTime? GrantRevoked)> Snapshot()
        {
            await using var db = f.Open();
            var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
            var currentJob = await db.Set<TelegramPublicationJobRecord>().SingleAsync();
            var currentGrant = await db.Set<TelegramReadGrantRecord>().SingleAsync(x => x.Id == grant.Id);
            return (pairing.Generation, pairing.State, currentJob.Revision, currentJob.State, currentJob.LocalDateFence,
                currentGrant.Revision, currentGrant.RevokedAtUtc);
        }
    }

    internal static void RegisterShopping(IServiceCollection services)
    {
        services.AddScoped<ITelegramShoppingActions, TelegramShoppingActions>();
        services.AddScoped<IEventLogWriter, EventLogWriter>();
    }

    internal sealed class ShoppingScenario(TelegramAnswerHarness answers) : IAsyncDisposable
    {
        public TelegramAnswerHarness Answers { get; } = answers;
        private TelegramDatabaseFixture Fixture => Answers.Fixture;

        public static async Task<ShoppingScenario> CreateAsync(IInterceptor? fault = null, bool enableRuntime = true,
            Action<IServiceCollection>? configure = null, bool enableLegacyApproval = true, IReadOnlyList<string>? readCapabilities = null, bool inference = false)
        {
            var f = await TelegramDatabaseFixture.CreateAsync(configure: services =>
                {
                    if (enableRuntime) RegisterShopping(services);
                    configure?.Invoke(services);
                },
                recoverAfterRestart: true, interceptor: fault);
            try
            {
                await f.Pair();
                await using var scope = f.Services.CreateAsyncScope();
                var lease = (await scope.ServiceProvider.GetRequiredService<TelegramStreamStore>()
                    .AcquireAsync(TelegramDatabaseFixture.BotId, f.Process.Id, default))!;
                var h = new TelegramAnswerHarness(f, lease);
                await h.Process([]);
                f.Bot.Count = 3;
                f.Stream.Snapshot = new(true, lease.Epoch);
                var manager = await f.Bind(f.ManagerId);
                var member = await f.Bind(f.MemberId, TelegramDatabaseFixture.HumanId + 1);
                Assert.Equal("Verified", (await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId,
                    [manager, member]))).State);
                var read = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
                await f.Send(new CreateTelegramReadGrantCommand(f.FamilyId, f.ManagerId, new(readCapabilities ?? ["Lists"],
                    true, [], "Europe/Madrid", 1, inference, read.Disclosures.Revision, true)));
                var scenario = new ShoppingScenario(h);
                if (enableRuntime && enableLegacyApproval) await scenario.SetConsent(true);
                return scenario;
            }
            catch { await f.DisposeAsync(); throw; }
        }

        public async Task SetConsent(bool enabled)
        {
            var status = await Fixture.Query(new GetTelegramIntegrationQuery(Fixture.FamilyId, Fixture.ManagerId));
            await Fixture.Send(new SetTelegramShoppingConsentCommand(Fixture.FamilyId, Fixture.ManagerId,
                new(status.Pairing!.Id, status.Pairing.Generation, status.ShoppingAction!.Revision, enabled)));
        }

        public async Task<Guid> AddList(string name, string kind, bool privateList = false)
        {
            await using var db = Fixture.Open();
            var list = SharedList.Create(ListId.New(), FamilyId.From(Fixture.FamilyId), ListName.Create(name),
                ListKind.Create(kind), null, null, null, Fixture.Clock.Now.UtcDateTime);
            db.Lists.Add(list);
            if (privateList) db.ListsContext.Entry(list).Property(x => x.Visibility).CurrentValue = ListVisibility.Private;
            await db.SaveChangesAsync();
            await db.SaveListsAsync();
            return list.Id.Value;
        }

        public async Task<IReadOnlyCollection<ListItem>> Items(Guid id)
        {
            await using var db = Fixture.Open();
            var typed = ListId.From(id);
            return (await db.Lists.Include(x => x.Items).SingleAsync(x => x.Id == typed)).Items;
        }

        public async Task<string> State(Guid id)
        {
            await using var db = Fixture.Open();
            return (await db.Set<TelegramExecutionRecord>().SingleAsync(x => x.Id == id)).State;
        }

        public async Task<string> Offer(string text, long id)
        {
            var offer = await Answers.Mention(text.TrimEnd(), id);
            Assert.True(await Answers.Produce(offer));
            await Answers.Deliver(offer);
            var match = Regex.Match(Fixture.Messages.Sent.Last().Text, @"confirma compra ([A-F0-9]{16})");
            Assert.True(match.Success);
            return match.Groups[1].Value;
        }

        public async Task<Guid> Accept(string code, long id, long sender = TelegramDatabaseFixture.HumanId)
        {
            await Answers.Process([Update($"@fixture_bot confirma compra {code}", id, sender)]);
            await using var db = Fixture.Open();
            return (await db.Set<TelegramExecutionRecord>().SingleAsync(x => x.UpdateId == id)).Id;
        }

        public JsonElement Update(string text, long id, long sender = TelegramDatabaseFixture.HumanId, bool mention = true) =>
            TelegramIngressPrivacyTests.Update(text, mention ? new[] { new { type = "mention", offset = 0, length = 12 } } : null,
                updateId: id, sender: sender, sent: Fixture.Clock.Now.UtcDateTime);

        public ValueTask DisposeAsync() => Fixture.DisposeAsync();
    }

    internal sealed class LoseCommittedShoppingAcknowledgement : DbTransactionInterceptor
    {
        private int armed;
        public bool FaultOccurred { get; private set; }
        public void Arm() => Volatile.Write(ref armed, 1);

        public override Task TransactionCommittedAsync(DbTransaction transaction, TransactionEndEventData eventData, CancellationToken ct = default)
        {
            if (Volatile.Read(ref armed) == 1
                && eventData.Context!.ChangeTracker.Entries<TelegramShoppingProposal>().Any(e => e.Entity.AddedItemId.HasValue
                    || e.Entity.IsFamilyAction && (e.Entity.ListId != Guid.Empty || e.Entity.CreatedPlanId is not null))
                && Interlocked.Exchange(ref armed, 0) == 1)
            {
                FaultOccurred = true;
                throw new IOException("Synthetic lost PostgreSQL commit acknowledgement.");
            }
            return Task.CompletedTask;
        }
    }
}
