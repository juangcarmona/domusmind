using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Application.Features.Lists.ArchiveList;
using DomusMind.Application.Features.Lists.CreateList;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Application.Features.Chats.Telegram.TelegramFamilyIntent;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramFamilyActionsPostgreSqlTests;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramShoppingPostgreSqlTests;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramOwlContextPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Transcript_keeps_two_topics_after_both_kinds_of_acknowledgement_loss()
    {
        var herd = new RecordedOwl();
        var wire = new LoseFirstOwlAcknowledgement(herd);
        var fault = new LoseCommittedShoppingAcknowledgement();
        await using var scenario = await TelegramOwlTranscript.OpenAsync(wire, fault);
        var result = await TelegramOwlTranscript.CompleteAsync(scenario, waitBeforeConfirmation: true, fault);
        Assert.NotEqual(result.NavidadListId, result.WeeklyListId);
        Assert.Equal(2, herd.Attempts.Count(a => a == wire.RetriedReceiptId));
        Assert.DoesNotContain(herd.Turns, turn => turn.Text.Contains("hoy", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(herd.Turns, turn => turn.Reply is not null && turn.Text.Contains("huevos", StringComparison.OrdinalIgnoreCase));
    }

    [TelegramPostgreSqlFact]
    public async Task Revalidated_restart_preserves_focus_but_rejects_old_buttons_and_archived_targets()
    {
        var owl = new RecordedOwl();
        await using var scenario = await TelegramOwlTranscript.OpenAsync(owl);
        var h = scenario.Answers;
        var f = h.Fixture;
        await Reply(h, "@fixture_bot Crea una lista de la compra para Navidad", 450);
        await ButtonReply(h, 451, "Crear lista");
        await Reply(h, "@fixture_bot Añade 2 litros de leche", 452);
        var old = Press(f, 453, "Activar y añadir");
        f.Clock.Now = f.Clock.Now.AddSeconds(61);
        await using var scope = f.Services.CreateAsyncScope();
        var stream = scope.ServiceProvider.GetRequiredService<TelegramStreamStore>();
        var next = (await stream.AcquireAsync(TelegramDatabaseFixture.BotId, f.Process.Id, default))!;
        f.Stream.Snapshot = new(true, next.Epoch);
        var successor = new TelegramAnswerHarness(f, next);
        await successor.Process([]);
        await scope.ServiceProvider.GetRequiredService<TelegramReceiverRecovery>()
            .RevalidateAsync(TelegramDatabaseFixture.BotId, next.OwnerId, next.Epoch, default);
        await successor.Process([old]);
        await using var db = f.Open();
        Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(row => row.UpdateId == 453));
        var list = Assert.Single(await db.Lists.AsNoTracking().ToListAsync());
        Assert.Empty(await scenario.Items(list.Id.Value));
        Assert.Contains("Navidad", await Reply(successor, "@fixture_bot Añade 2 litros de leche", 454));
        await ButtonReply(successor, 455, "Cancelar");
        Assert.Empty(await scenario.Items(list.Id.Value));
        await f.Send(new ArchiveListCommand(list.Id.Value, f.ManagerId));
        Assert.Contains("No encuentro esa lista", await Reply(successor, "@fixture_bot Volvamos a Navidad", 456));
        Assert.Empty(await scenario.Items(list.Id.Value));
        Assert.Equal(2, (await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync()).FamilyActionDisclosureRevision);
        Assert.Single(owl.Turns.Select(t => t.Actor).Distinct());
    }

    [TelegramPostgreSqlFact]
    public async Task Expired_ack_gap_blocks_previous_implicit_focus_but_accepts_explicit_destination()
    {
        var owl = new RecordedOwl();
        await using var scenario = await TelegramOwlTranscript.OpenAsync(owl);
        var h = scenario.Answers;
        var f = h.Fixture;
        await Reply(h, "@fixture_bot Crea una lista de la compra llamada Compra semanal", 460);
        await ButtonReply(h, 461, "Crear lista");
        await Reply(h, "@fixture_bot Crea una lista para Navidad", 462);
        await ButtonReply(h, 463, "Crear lista");

        owl.RejectName = "Navidad";
        await using var renewal = f.Services.CreateAsyncScope();
        Assert.False(await renewal.ServiceProvider.GetRequiredService<TelegramOwlReceipts>().ReconcileAsync(null, default));
        var store = renewal.ServiceProvider.GetRequiredService<TelegramStreamStore>();
        for (var tick = 0; tick < 22; tick++)
        {
            f.Clock.Now = f.Clock.Now.AddSeconds(30);
            Assert.Equal(1, await store.RenewAsync(TelegramDatabaseFixture.BotId, h.Lease.OwnerId, h.Lease.Epoch, default));
        }

        Assert.Contains("Indica el nombre de la lista", await Reply(h, "@fixture_bot Añade 2 litros de leche", 464));
        await using var db = f.Open();
        var committed = await db.Lists.AsNoTracking().ToListAsync();
        Assert.Equal(2, committed.Count);
        foreach (var list in committed) Assert.Empty(await scenario.Items(list.Id.Value));
        Assert.True(await db.Set<TelegramOwlReceipt>().AnyAsync(r => r.ResourceName == "Navidad" && r.Closed
            && r.AcknowledgedAtUtc == null && r.Outcome == "applied"));
        Assert.Equal(2, owl.Attempts.Count);
        Assert.Contains("Navidad", await Reply(h, "@fixture_bot Añade 2 litros de leche a la lista Navidad", 465));
        owl.RejectName = null;
        await ButtonReply(h, 466, "Activar y añadir");
        var nav = Assert.Single(committed, list => list.Name.Value == "Navidad");
        var weekly = Assert.Single(committed, list => list.Name.Value == "Compra semanal");
        Assert.Single(await scenario.Items(nav.Id.Value));
        Assert.Empty(await scenario.Items(weekly.Id.Value));
    }

    [TelegramPostgreSqlFact]
    public async Task Six_remembered_topics_show_only_current_choices_and_a_later_archive_withholds_markup()
    {
        var owl = new RecordedOwl();
        await using var scenario = await TelegramOwlTranscript.OpenAsync(owl);
        var h = scenario.Answers;
        var f = h.Fixture;
        await using var db = f.Open();
        var binding = await db.Set<TelegramIdentityBindingRecord>().AsNoTracking()
            .SingleAsync(b => b.TelegramUserId == TelegramDatabaseFixture.HumanId);
        var pairing = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync();
        var now = f.Clock.Now.UtcDateTime;
        var topics = new List<TelegramOwlTarget>();
        for (var index = 0; index < 6; index++)
        {
            var name = $"Compra {index + 1}";
            var listId = await scenario.AddList(name, "shopping");
            var result = new TelegramExecutionRecord
            {
                Id = Guid.NewGuid(), PairingId = pairing.Id, FamilyId = pairing.FamilyId, BindingId = binding.Id,
                BindingRevision = binding.Revision, PairingGeneration = pairing.Generation, BotId = pairing.BotId,
                ChatId = pairing.ChatId, UpdateId = 500 + index, StreamEpoch = h.Lease.Epoch, State = "Confirmed",
                ReceivedAtUtc = now, SourceSentAtUtc = now, BodyExpiresAtUtc = now.AddHours(24),
            };
            db.Add(result);
            db.Add(new TelegramOwlReceipt
            {
                ExecutionId = result.Id, TurnId = Guid.NewGuid(), Outcome = "applied", ResourceId = listId,
                ResourceName = name, Closed = true, AcknowledgedAtUtc = now, ExpiresAtUtc = now.AddMinutes(10),
            });
            topics.Add(new(Guid.NewGuid(), listId, name));
            if (index >= 2) await f.Send(new ArchiveListCommand(listId, f.ManagerId));
        }
        await db.SaveChangesAsync();
        owl.Choices = topics.ToArray();

        await Reply(h, "@fixture_bot Añade pan", 530);
        var labels = f.Messages.Keyboards.Last().Buttons.Select(b => b.Text).ToArray();
        Assert.Equal(["1. Compra 1", "2. Compra 2", "Cancelar"], labels);
        var next = await h.Mention("@fixture_bot Añade pan", 531);
        Assert.True(await h.Produce(next));
        await f.Send(new ArchiveListCommand(topics[1].ResourceId, f.ManagerId));
        var sent = f.Messages.Sent.Count;
        await h.Deliver(next);
        Assert.Equal(sent, f.Messages.Sent.Count);
        Assert.Equal("Cancelled", await scenario.State(next));
    }

    [TelegramPostgreSqlFact]
    public async Task First_explicit_resume_bootstraps_a_web_created_list_and_asks_on_case_collision()
    {
        var owl = new RecordedOwl();
        await using var scenario = await TelegramOwlTranscript.OpenAsync(owl);
        var h = scenario.Answers;
        var f = h.Fixture;
        var first = await f.Send(new CreateListCommand(f.FamilyId, "Navidad", "shopping", null, null, f.ManagerId));
        await using var db = f.Open();
        Assert.Empty(await db.Set<TelegramOwlReceipt>().ToListAsync());
        Assert.Contains("Seguimos con «Navidad»", await Reply(h, "@fixture_bot Volvamos a navidad", 550));
        Assert.Single(await db.Lists.ToListAsync());
        Assert.Empty(await scenario.Items(first.ListId));

        var duplicate = await f.Send(new CreateListCommand(f.FamilyId, "NAVIDAD", "shopping", null, null, f.ManagerId));
        var ambiguous = await Reply(h, "@fixture_bot Volvamos a Navidad", 551);
        Assert.Contains("varias listas", ambiguous);
        Assert.Equal(3, f.Messages.Keyboards.Last().Buttons.Count);
        var chooseUpper = Assert.Single(f.Messages.Keyboards.Last().Buttons, item => item.Text.EndsWith(". NAVIDAD"));
        Assert.Contains("Seguimos con «NAVIDAD»", await ButtonReply(h, 552, chooseUpper.Text));
        Assert.EndsWith($"/lists/{duplicate.ListId:D}", Assert.Single(f.Messages.Keyboards.Last().Buttons).Url);
        Assert.Empty(await db.Set<TelegramShoppingProposal>().Where(x => x.ShoppingResult != null).ToListAsync());
        Assert.Equal(2, await db.Lists.CountAsync());
        Assert.Equal(2, await db.Set<TelegramOwlReceipt>().CountAsync(r => r.Outcome == "read"));
        Assert.Equal(2, (await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync()).FamilyActionDisclosureRevision);
    }

    private sealed class RecordedOwl : ITelegramOwlCoordinator
    {
        private readonly Dictionary<Guid, TelegramOwlTarget> _focus = [];
        private readonly Dictionary<(Guid Actor, string Name), TelegramOwlTarget> _topics = [];
        private readonly Dictionary<Guid, TelegramOwlTarget> _receipts = [];
        private readonly HashSet<Guid> _acknowledged = [];
        private readonly HashSet<Guid> _choiceTurns = [];
        public List<Guid> Attempts { get; } = [];
        public string? RejectName { get; set; }
        public TelegramOwlTarget[] Choices { get; set; } = [];
        public List<(Guid Actor, string Text, Guid? Reply)> Turns { get; } = [];

        public Task<TelegramOwlTurn?> TurnAsync(TelegramOwlSubject subject, Guid turnId, string text, DateOnly? date,
            IReadOnlyList<string> allowedIntents, Guid? replyToReceiptId, TelegramOwlChoice? choice, CancellationToken ct)
        {
            Turns.Add((subject.ActorId, text, replyToReceiptId));
            var named = text.Contains("Navidad", StringComparison.OrdinalIgnoreCase) ? "Navidad"
                : text.Contains("semanal", StringComparison.OrdinalIgnoreCase) ? "Compra semanal" : null;
            if (Choices.Length > 0 && named is null)
            {
                _choiceTurns.Add(turnId);
                return Task.FromResult<TelegramOwlTurn?>(new(turnId, "clarify", null, null, Choices, "choose_topic"));
            }
            var target = named is not null ? null : replyToReceiptId is { } reply
                ? _receipts.GetValueOrDefault(reply) : _focus.GetValueOrDefault(subject.ActorId);
            if (text.StartsWith("Volvamos", StringComparison.OrdinalIgnoreCase))
                return Task.FromResult<TelegramOwlTurn?>(new(turnId, "resumed",
                    target is null ? new ResumeShopping(TelegramFamilyActionPlanning.ShoppingResumeName(text)!) : null,
                    target, [], null));
            TelegramFamilyIntent intent = text switch
            {
                _ when text.Contains("hoy") => new ReadAgenda(date!.Value, false),
                _ when text.Contains("ensayo") => new CreateSelfAgendaEvent("Ensayo", date!.Value.AddDays(1), new(20, 0)),
                _ when text.StartsWith("Crea") => new CreateShoppingList(named!),
                _ when text.StartsWith("Marca") => new PurchaseShoppingProducts(named, ["leche"]),
                _ when text.Contains("comprar") => new ReadPendingShopping(named),
                _ when text.Contains("leche") => new AddShoppingProducts(named, [new("leche", "2 litros")]),
                _ when text.Contains("turrón") => new AddShoppingProducts(named, [new("turrón")]),
                _ when text.Contains("huevos") => new AddShoppingProducts(named, [new("huevos", "6")]),
                _ => new AddShoppingProducts(named, [new("pan")]),
            };
            Assert.Contains(intent.Kind, allowedIntents);
            return Task.FromResult<TelegramOwlTurn?>(new(turnId, "proposed", intent, target, [], null));
        }

        public Task<bool> AcknowledgeAsync(TelegramOwlSubject subject, Guid turnId, Guid receiptId, string outcome,
            Guid? resourceId, string? resourceName, CancellationToken ct)
        {
            Attempts.Add(receiptId);
            if (_choiceTurns.Contains(turnId) || resourceName is not null && resourceName == RejectName)
                return Task.FromResult(false);
            if (_acknowledged.Add(receiptId) && resourceId is { } id && resourceName is not null && outcome is "applied" or "read")
            {
                var old = _topics.GetValueOrDefault((subject.ActorId, resourceName));
                var target = new TelegramOwlTarget(old?.TopicId ?? Guid.NewGuid(), id, resourceName);
                _topics[(subject.ActorId, resourceName)] = target;
                _focus[subject.ActorId] = target;
                _receipts[receiptId] = target;
            }
            return Task.FromResult(true);
        }
    }
}
