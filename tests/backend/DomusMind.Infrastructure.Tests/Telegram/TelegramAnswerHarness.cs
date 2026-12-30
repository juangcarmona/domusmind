using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Responsibilities.ValueObjects;
using DomusMind.Domain.Shared;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.ValueObjects;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Modules.Responsibilities.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

internal sealed class TelegramAnswerHarness(TelegramDatabaseFixture fixture, TelegramStreamRecord lease)
{
    public TelegramDatabaseFixture Fixture { get; } = fixture;
    public TelegramStreamRecord Lease { get; } = lease;
    public Guid SharedListId { get; private set; }
    public Guid PrivateListId { get; private set; }
    public Guid AreaId { get; private set; }
    public DateOnly Day => DateOnly.FromDateTime(Fixture.Clock.Now.UtcDateTime);
    public static async Task<TelegramAnswerHarness> CreateAsync(TelegramDatabaseFixture f, bool inference = false, IReadOnlyList<string>? capabilities = null)
    {
        await f.Pair();
        await using var scope = f.Services.CreateAsyncScope();
        var lease = (await scope.ServiceProvider.GetRequiredService<TelegramStreamStore>()
            .AcquireAsync(TelegramDatabaseFixture.BotId, f.Process.Id, default))!;
        var h = new TelegramAnswerHarness(f, lease);
        await h.Process([]);
        var binding = await f.Bind(f.ManagerId); f.Stream.Snapshot = new(true, lease.Epoch);
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding]));
        await h.SeedSources();
        var settings = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        await f.Send(new CreateTelegramReadGrantCommand(f.FamilyId, f.ManagerId, new(capabilities ?? ["Agenda", "Tasks", "Lists", "Areas"],
            true, [], "Europe/Madrid", 1, inference, settings.Disclosures.Revision, true)));
        return h;
    }
    public async Task<Guid> Mention(string text, long id = 100)
    {
        var at = text.IndexOf("@fixture_bot", StringComparison.Ordinal);
        var entity = text.StartsWith('/') ? new { type = "bot_command", offset = 0, length = text.Length }
            : new { type = "mention", offset = at, length = 12 };
        Assert.True(entity.offset >= 0);
        await Process([TelegramIngressPrivacyTests.Update(text, new[] { entity },
            updateId: id, sent: Fixture.Clock.Now.UtcDateTime)]);
        await using var db = Fixture.Open();
        return (await db.Set<TelegramExecutionRecord>().SingleAsync(x => x.UpdateId == id)).Id;
    }
    public async Task Process(System.Text.Json.JsonElement[] batch)
    {
        await using var scope = Fixture.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>().ProcessAsync(new(TelegramDatabaseFixture.BotId, "fixture_bot"),
            Lease.OwnerId, Lease.Epoch, TelegramMentionFilter.Normalize(batch, new(TelegramDatabaseFixture.BotId, "fixture_bot")), default);
    }
    public async Task<bool> Produce(Guid id)
    { await using var scope = Fixture.Services.CreateAsyncScope(); return await scope.ServiceProvider.GetRequiredService<TelegramAnswerExecution>().ProduceAsync(id, default); }
    public async Task Deliver(Guid id)
    { await using var scope = Fixture.Services.CreateAsyncScope(); await scope.ServiceProvider.GetRequiredService<TelegramResultDelivery>().DeliverAsync(id, default); }
    internal async Task SeedSources()
    {
        var f = Fixture; var family = FamilyId.From(f.FamilyId); var now = f.Clock.Now.UtcDateTime;
        await using var db = f.Open(); var color = HexColor.From("#AABBCC");
        var plan = CalendarEvent.Create(CalendarEventId.New(), family, EventTitle.Create("Cita compartida"), null,
            EventTime.Moment(Day, new TimeOnly(10, 0)), color, now);
        db.CalendarEvents.Add(plan);
        await using (var tasks = f.OpenTasks())
        {
            tasks.Set<HouseholdTask>().Add(HouseholdTask.Create(TaskId.New(), family, TaskTitle.Create("Tarea compartida"), null,
                TaskSchedule.WithDueDate(Day), color, now));
            await tasks.SaveChangesAsync();
        }
        var list = SharedList.Create(ListId.New(), family, ListName.Create("Compra compartida"), ListKind.Create("general"), null, null, null, now);
        var item = list.AddItem(ListItemId.New(), ListItemName.Create("Pan compartido"), null, null, now);
        list.SetItemTemporal(item.Id, Day, null, null, now); SharedListId = list.Id.Value; db.Lists.Add(list);
        var hidden = SharedList.Create(ListId.New(), family, ListName.Create("PRIVATE-LIST-SENTINEL"), ListKind.Create("general"), null, null, null, now);
        var privateItem = hidden.AddItem(ListItemId.New(), ListItemName.Create("PRIVATE-ITEM-SENTINEL"), null, null, now);
        hidden.SetItemTemporal(privateItem.Id, Day, null, null, now); PrivateListId = hidden.Id.Value;
        db.Lists.Add(hidden); db.ListsContext.Entry(hidden).Property(x => x.Visibility).CurrentValue = ListVisibility.Private;
        var unknown = SharedList.Create(ListId.New(), family, ListName.Create("UNKNOWN-LIST-SENTINEL"), ListKind.Create("general"), null, null, null, now);
        db.Lists.Add(unknown); db.ListsContext.Entry(unknown).Property(x => x.Visibility).CurrentValue = ListVisibility.Unknown;
        var area = ResponsibilityDomain.Create(ResponsibilityDomainId.New(), family, ResponsibilityAreaName.Create("Área compartida"), color, now);
        area.AssignPrimaryOwner(MemberId.From(f.ManagerPersonId)); AreaId = area.Id.Value;
        await using (var areas = new ResponsibilitiesDbContext(ResponsibilitiesPersistence.Options(f.ConnectionString)))
        { areas.Areas.Add(area); await areas.SaveChangesAsync(); }
        var otherFamily = Family.Create(FamilyId.New(), FamilyName.Create("Other fixture"), "es", now); db.Families.Add(otherFamily);
        db.CalendarEvents.Add(CalendarEvent.Create(CalendarEventId.New(), otherFamily.Id, EventTitle.Create("CROSS-HOUSEHOLD-SENTINEL"), null, EventTime.Day(Day), color, now));
        var connection = ExternalCalendarConnection.Connect(ExternalCalendarConnectionId.New(), family, MemberId.From(f.ManagerPersonId),
            ExternalCalendarProvider.Microsoft, "synthetic-account", "private@fixture.invalid", null, null, now);
        connection.AddOrUpdateFeed("synthetic-feed", "Private feed", true, true, now); db.ExternalCalendarConnections.Add(connection);
        db.CalendarContext.Set<ExternalCalendarEntry>().Add(new() { Id = Guid.NewGuid(), ConnectionId = connection.Id.Value, FeedId = connection.Feeds.Single().Id,
            Provider = "microsoft", ExternalEventId = "synthetic-event", Title = "OWNER-ONLY-EXTERNAL-SENTINEL", StartsAtUtc = now,
            EndsAtUtc = now.AddHours(1), Status = "busy", LastSeenAtUtc = now, CreatedAtUtc = now, UpdatedAtUtc = now });
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync();
        await db.SaveListsAsync();
        await db.SaveCalendarAsync();
        // Unknown persisted visibility must be filtered before enum/domain materialization.
        await db.ListsContext.Database.ExecuteSqlInterpolatedAsync($"UPDATE lists.shared_lists SET visibility = {"Future"} WHERE id = {unknown.Id.Value}");
    }
}
