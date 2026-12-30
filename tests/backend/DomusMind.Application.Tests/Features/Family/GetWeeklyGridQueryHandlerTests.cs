using static DomusMind.Modules.Family.GetWeeklyGrid;
using DomusMind.Application.Tests.Features.Calendar;
using DomusMind.Application.Tests.Features.Responsibilities;
using DomusMind.Modules.Responsibilities.Persistence;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Application.Tests.Features.Lists;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Domain.Shared;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using DomusMind.Domain.Tasks.ValueObjects;
using DomusMind.Modules.Family.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Family;

public sealed class GetWeeklyGridQueryHandlerTests
{
    private static FamilyDbContext CreateDb()
        => new(new DbContextOptionsBuilder<FamilyDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static GetWeeklyGridQueryHandler BuildHandler(
        FamilyDbContext db,
        StubFamilyTimelineAuthorizationService? auth = null)
        => new(db, auth ?? new StubFamilyTimelineAuthorizationService(),
            TestLists.Reader(db), db.TaskReader(), new ResponsibilityAreaReader(db.Areas()),
            TestCalendar.Plans(db), TestCalendar.Entries(db));

    private static Domain.Family.Family MakeFamily(FamilyId familyId, params (MemberId Id, string Name)[] members)
    {
        var family = Domain.Family.Family.Create(
            familyId, FamilyName.Create("Test Family"), null, DateTime.UtcNow);
        foreach (var (id, name) in members)
            family.AddMember(id, MemberName.Create(name), MemberRole.Create("Adult"), DateTime.UtcNow);
        family.ClearDomainEvents();
        return family;
    }

    private static Domain.Calendar.CalendarEvent MakeEvent(
        FamilyId familyId,
        string title,
        DateOnly date,
        TimeOnly? time = null,
        MemberId? participant = null)
    {
        var eventTime = time.HasValue
            ? EventTime.Moment(date, time.Value)
            : EventTime.Day(date);
        var evt = Domain.Calendar.CalendarEvent.Create(
            CalendarEventId.New(), familyId,
            EventTitle.Create(title), null,
            eventTime,
            HexColor.From("#3B82F6"),
            DateTime.UtcNow);
        if (participant is not null)
            evt.AddParticipant(participant.Value);
        return evt;
    }

    private static HouseholdTask MakeTask(
        FamilyId familyId,
        string title,
        DateOnly? dueDate = null,
        MemberId? assignee = null)
    {
        var schedule = dueDate.HasValue
            ? TaskSchedule.WithDueDate(dueDate.Value)
            : TaskSchedule.NoSchedule();
        var task = HouseholdTask.Create(
            TaskId.New(), familyId,
            TaskTitle.Create(title), null,
            schedule,
            HexColor.From("#3B82F6"),
            DateTime.UtcNow);
        if (assignee is not null)
            task.Assign(assignee.Value);
        return task;
    }

    private static Routine MakeRoutine(FamilyId familyId, string name)
        => Routine.Create(
            RoutineId.New(), familyId,
            RoutineName.Create(name),
            RoutineScope.Household,
            HexColor.From("#3B82F6"),
            RoutineSchedule.Weekly(
                new[] { DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday,
                         DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday }),
            null,
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

    private static SharedList MakeList(FamilyId familyId, string name = "Groceries")
        => SharedList.Create(
            ListId.New(),
            familyId,
            ListName.Create(name),
            ListKind.Create("General"),
            areaId: null,
            linkedEntityType: null,
            linkedEntityId: null,
            createdAtUtc: DateTime.UtcNow);

    // ---- Authorization / guarding ----

    [Fact]
    public async Task Handle_AccessDenied_ThrowsFamilyException()
    {
        var db = CreateDb();
        var auth = new StubFamilyTimelineAuthorizationService { CanAccess = false };
        var handler = BuildHandler(db, auth);

        var act = () => handler.Handle(
            new GetWeeklyGridQuery(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow), Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<FamilyException>()
            .Where(e => e.Code == FamilyErrorCode.AccessDenied);
    }

    [Fact]
    public async Task Handle_FamilyNotFound_ThrowsFamilyException()
    {
        var db = CreateDb();
        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new GetWeeklyGridQuery(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow), Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<FamilyException>()
            .Where(e => e.Code == FamilyErrorCode.FamilyNotFound);
    }

    // ---- UTC normalization ----

    [Fact]
    public async Task Handle_DateOnlyWeekStart_ReturnsCorrectWeekStartString()
    {
        // DateOnly has no Kind concept; verify the handler returns the ISO date string correctly
        var weekStart = new DateOnly(2026, 3, 16);

        var db = CreateDb();
        var familyId = FamilyId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId));
        await db.SaveAllAsync();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        result.WeekStart.Should().Be("2026-03-16");
        result.WeekEnd.Should().Be("2026-03-22");
    }

    [Fact]
    public async Task Handle_WeekStartDateOnly_ReturnsMatchingWeekStartInResponse()
    {
        var weekStart = new DateOnly(2026, 3, 16);
        var db = CreateDb();
        var familyId = FamilyId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId));
        await db.SaveAllAsync();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        result.WeekStart.Should().Be("2026-03-16");
        result.WeekEnd.Should().Be("2026-03-22");
    }

    // ---- Omitted / defaulted weekStart ----

    [Fact]
    public async Task Handle_WhenWeekStartIsCurrentWeek_ReturnsSevenDayCells()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId, (memberId, "Alice")));
        await db.SaveAllAsync();
        var handler = BuildHandler(db);

        var weekStart = DateOnly.FromDateTime(DateTime.UtcNow);
        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        result.Members.Should().ContainSingle();
        result.Members.First().Cells.Should().HaveCount(7);
    }

    // ---- Event inclusion in range ----

    [Fact]
    public async Task Handle_EventInsideWeekWindow_AppearsInMemberCell()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId, (memberId, "Bob")));

        var weekStart = new DateOnly(2026, 3, 16);
        var eventDate = weekStart.AddDays(2); // Wednesday
        TestCalendar.Add(db, MakeEvent(familyId, "School Run", eventDate, new TimeOnly(9, 0), memberId));
        await db.SaveAllAsync();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        var wednesdayCell = result.Members.First().Cells.Single(c => c.Date == eventDate.ToString("yyyy-MM-dd"));
        wednesdayCell.Events.Should().ContainSingle(e => e.Title == "School Run");
    }

    [Fact]
    public async Task SharedFamilyGridKeepsEntriesAndRedactsPrivateAndReducedDetailsForEveryViewer()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var owner = MemberId.New();
        var other = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId, (owner, "Owner"), (other, "Other")));
        var now = DateTime.UtcNow;
        var connectionId = ExternalCalendarConnectionId.New();
        var connection = ExternalCalendarConnection.Connect(connectionId, familyId, owner, ExternalCalendarProvider.Microsoft,
            "account", "owner@example.test", null, null, now);
        var feed = ExternalCalendarFeed.Create(connectionId, "calendar", "Calendar", true, true, now);
        feed.SetDefaultSharingLabel("Work", now);
        var day = new DateOnly(2026, 3, 18);
        var reduced = MakeExternalEntry(connectionId, feed.Id, day, now, "Sensitive work title");
        reduced.Location = "Secret location";
        reduced.OpenInProviderUrl = "https://example.test/secret";
        var privateEntry = MakeExternalEntry(connectionId, feed.Id, day, now, "Private appointment");
        privateEntry.ProviderSensitivity = "private";
        var visible = MakeExternalEntry(connectionId, feed.Id, day, now, "Family appointment");
        visible.SharingOverrideMode = "full";
        TestCalendar.For(db).Set<ExternalCalendarConnection>().Add(connection);
        TestCalendar.For(db).Set<ExternalCalendarFeed>().Add(feed);
        TestCalendar.For(db).Set<ExternalCalendarEntry>().AddRange(reduced, privateEntry, visible);
        await db.SaveAllAsync();

        foreach (var viewer in new[] { owner.Value, other.Value })
        {
            var grid = await BuildHandler(db).Handle(new GetWeeklyGridQuery(familyId.Value,
                new DateOnly(2026, 3, 16), viewer), CancellationToken.None);
            var events = grid.Members.Single(m => m.MemberId == owner.Value).Cells
                .Single(c => c.Date == day.ToString("yyyy-MM-dd")).Events;
            events.Select(e => e.Title).Should().BeEquivalentTo("Work", "Busy", "Family appointment");
            var work = events.Single(e => e.Title == "Work");
            work.Time.Should().Be("10:00");
            work.Location.Should().BeNull();
            work.OpenInProviderUrl.Should().BeNull();
            events.Single(e => e.Title == "Busy").Time.Should().Be("10:00");
        }
    }

    [Fact]
    public async Task GoogleAllDayEventAppearsInBothDaysOfTheWebAgenda()
    {
        await using var db = CreateDb();
        var family = FamilyId.New();
        var member = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(family, (member, "Alice")));
        var connectionId = ExternalCalendarConnectionId.New();
        var now = DateTime.UtcNow;
        var connection = ExternalCalendarConnection.Connect(connectionId, family, member,
            ExternalCalendarProvider.Google, "account", "owner@example.test", null, null, now);
        var feed = MakeFeed(connectionId, now, selected: true);
        feed.SetHouseholdVisibility(true, now);
        var day = new DateOnly(2026, 3, 30);
        var entry = MakeExternalEntry(connectionId, feed.Id, day, now, provider: ExternalCalendarProviderNames.Google);
        entry.IsAllDay = true;
        entry.OriginalTimezone = "Europe/Madrid";
        entry.StartsAtUtc = new DateTime(2026, 3, 29, 22, 0, 0, DateTimeKind.Utc);
        entry.EndsAtUtc = new DateTime(2026, 3, 31, 22, 0, 0, DateTimeKind.Utc);
        TestCalendar.For(db).Set<ExternalCalendarConnection>().Add(connection);
        TestCalendar.For(db).Set<ExternalCalendarFeed>().Add(feed);
        TestCalendar.For(db).Set<ExternalCalendarEntry>().Add(entry);
        await db.SaveAllAsync();

        var grid = await BuildHandler(db).Handle(new GetWeeklyGridQuery(family.Value, day, Guid.NewGuid()), CancellationToken.None);
        var cells = grid.Members.Single(row => row.MemberId == member.Value).Cells
            .SelectMany(cell => cell.Events.Where(item => item.EventId == entry.Id).Select(item => (cell.Date, item.EndDate)));
        cells.Should().Equal(("2026-03-30", "2026-03-31"), ("2026-03-31", "2026-03-31"));
    }

    [Fact]
    public async Task Handle_ImportedExternalEvent_AppearsInCorrectMemberCellAsReadOnly()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId, (memberId, "Bob")));

        var now = DateTime.UtcNow;
        var connectionId = ExternalCalendarConnectionId.New();
        var connection = ExternalCalendarConnection.Connect(
            connectionId,
            familyId,
            memberId,
            ExternalCalendarProvider.Microsoft,
            "provider-account",
            "bob@outlook.com",
            "Bob Outlook",
            "common",
            now);

        var feed = ExternalCalendarFeed.Create(
            connectionId,
            "cal-1",
            "Calendar",
            true,
            true,
            now);

        TestCalendar.For(db).Set<ExternalCalendarConnection>().Add(connection);
        TestCalendar.For(db).Set<ExternalCalendarFeed>().Add(feed);

        var weekStart = new DateOnly(2026, 3, 16);
        var externalDate = weekStart.AddDays(2);
        TestCalendar.For(db).Set<ExternalCalendarEntry>().Add(new ExternalCalendarEntry
        {
            Id = Guid.NewGuid(),
            ConnectionId = connectionId.Value,
            FeedId = feed.Id,
            Provider = "microsoft",
            ProviderSensitivity = "normal",
            ExternalEventId = "evt-1",
            Title = "Math Class",
            StartsAtUtc = externalDate.ToDateTime(new TimeOnly(14, 0), DateTimeKind.Utc),
            EndsAtUtc = externalDate.ToDateTime(new TimeOnly(15, 0), DateTimeKind.Utc),
            IsAllDay = false,
            Status = "confirmed",
            OpenInProviderUrl = "https://outlook.office.com/calendar/item/1",
            IsDeleted = false,
            LastSeenAtUtc = now,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        });

        await db.SaveAllAsync();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        var wednesdayCell = result.Members.First().Cells.Single(c => c.Date == externalDate.ToString("yyyy-MM-dd"));
        var external = wednesdayCell.Events.Should().ContainSingle(e => e.Title == "Math Class").Which;

        external.IsReadOnly.Should().BeTrue();
        external.Source.Should().Be("external_calendar");
        external.ProviderLabel.Should().Be("Outlook");
        external.OpenInProviderUrl.Should().Be("https://outlook.office.com/calendar/item/1");
    }

    [Fact]
    public async Task Handle_ImportedEntries_UseTheDayAndHourOfTheHouseholdTimeZone()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        var family = MakeFamily(familyId, (memberId, "Bob"));
        family.TryInitializeTimeZone("Europe/Madrid", DateTime.UtcNow);
        db.Set<Domain.Family.Family>().Add(family);
        var now = DateTime.UtcNow;
        var connectionId = ExternalCalendarConnectionId.New();
        TestCalendar.For(db).Set<ExternalCalendarConnection>().Add(ExternalCalendarConnection.Connect(connectionId, familyId, memberId,
            ExternalCalendarProvider.Microsoft, "provider-account", "bob@outlook.com", "Bob Outlook", "common", now));
        var feed = ExternalCalendarFeed.Create(connectionId, "cal-1", "Calendar", true, true, now);
        TestCalendar.For(db).Set<ExternalCalendarFeed>().Add(feed);

        // Madrid is one hour ahead of UTC in this week.
        var monday = new DateOnly(2026, 3, 16);
        TestCalendar.For(db).Set<ExternalCalendarEntry>().AddRange(
            Entry("Dentist", new(2026, 3, 18, 14, 0, 0), new(2026, 3, 18, 15, 0, 0)),
            Entry("Night call", new(2026, 3, 18, 23, 30, 0), new(2026, 3, 19, 0, 15, 0)),
            Entry("Train on the first minutes of the week", new(2026, 3, 15, 23, 10, 0), new(2026, 3, 15, 23, 40, 0)),
            Entry("Dinner until midnight", new(2026, 3, 20, 20, 0, 0), new(2026, 3, 20, 23, 0, 0)),
            Entry("Day off", new(2026, 3, 17), new(2026, 3, 18), allDay: true));
        await db.SaveAllAsync();

        var result = await BuildHandler(db).Handle(new GetWeeklyGridQuery(familyId.Value, monday, Guid.NewGuid()), CancellationToken.None);

        result.Members.Single().Cells
            .SelectMany(cell => cell.Events.Select(e => (cell.Date, e.Title, e.Time, e.EndDate, e.EndTime)))
            .Should().BeEquivalentTo(new (string, string, string?, string?, string?)[]
            {
                ("2026-03-16", "Train on the first minutes of the week", "00:10", "2026-03-16", "00:40"),
                ("2026-03-17", "Day off", null, "2026-03-17", null),
                ("2026-03-18", "Dentist", "15:00", "2026-03-18", "16:00"),
                ("2026-03-19", "Night call", "00:30", "2026-03-19", "01:15"),
                ("2026-03-20", "Dinner until midnight", "21:00", "2026-03-21", "00:00"),
            });

        ExternalCalendarEntry Entry(string title, DateTime starts, DateTime ends, bool allDay = false) => new()
        {
            Id = Guid.NewGuid(), ConnectionId = connectionId.Value, FeedId = feed.Id, Provider = "microsoft", ProviderSensitivity = "normal",
            ExternalEventId = title, Title = title, IsAllDay = allDay, Status = "confirmed",
            StartsAtUtc = DateTime.SpecifyKind(starts, DateTimeKind.Utc), EndsAtUtc = DateTime.SpecifyKind(ends, DateTimeKind.Utc),
            LastSeenAtUtc = now, CreatedAtUtc = now, UpdatedAtUtc = now,
        };
    }

    [Fact]
    public async Task Handle_EventOutsideWeekWindow_IsExcluded()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId, (memberId, "Carol")));

        var weekStart = new DateOnly(2026, 3, 16);
        var outsideEvent = weekStart.AddDays(8); // beyond the window
        TestCalendar.Add(db, MakeEvent(familyId, "Future Event", outsideEvent, null, memberId));
        await db.SaveAllAsync();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        result.Members.First().Cells.SelectMany(c => c.Events).Should().BeEmpty();
    }

    // ---- Task inclusion in range ----

    [Fact]
    public async Task Handle_TaskDueInsideWeekWindow_AppearsInMemberCell()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId, (memberId, "Dan")));

        var weekStart = new DateOnly(2026, 3, 16);
        var dueDate = weekStart.AddDays(1); // Tuesday
        db.Tasks().Set<HouseholdTask>().Add(MakeTask(familyId, "Take out bins", dueDate, memberId));
        await db.SaveAllAsync();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        var tuesdayCell = result.Members.First().Cells.Single(c => c.Date == dueDate.ToString("yyyy-MM-dd"));
        tuesdayCell.Tasks.Should().ContainSingle(t => t.Title == "Take out bins");
    }

    [Fact]
    public async Task Handle_TaskDueOutsideWeekWindow_IsExcluded()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId, (memberId, "Eve")));

        var weekStart = new DateOnly(2026, 3, 16);
        var pastTask = weekStart.AddDays(-1); // before the window
        db.Tasks().Set<HouseholdTask>().Add(MakeTask(familyId, "Old task", pastTask, memberId));
        await db.SaveAllAsync();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        result.Members.First().Cells.SelectMany(c => c.Tasks).Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_TemporalListItem_WithDueDate_ProjectsIntoSharedDayCell()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId, (memberId, "Pat")));

        var weekStart = new DateOnly(2026, 3, 16);
        var dueDate = weekStart.AddDays(2);

        var list = MakeList(familyId, "School");
        var itemId = ListItemId.New();
        list.AddItem(itemId, ListItemName.Create("Permission slip"), null, null, DateTime.UtcNow);
        list.SetItemTemporal(itemId, dueDate, null, null, DateTime.UtcNow);
        TestLists.Add(db, list);
        await db.SaveAllAsync();

        var handler = BuildHandler(db);
        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        var dayCell = result.SharedCells.Single(c => c.Date == dueDate.ToString("yyyy-MM-dd"));
        var projected = dayCell.ListItems.Should().ContainSingle().Which;
        projected.Title.Should().Be("Permission slip");
        projected.ListName.Should().Be("School");
        projected.DueDate.Should().Be(dueDate.ToString("yyyy-MM-dd"));
    }

    [Fact]
    public async Task Handle_TemporalListItem_WithReminderOrRepeatOnly_ProjectsIntoSharedDayCell()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId, (memberId, "Pat")));

        var weekStart = new DateOnly(2026, 3, 16); // Monday
        var reminderDate = weekStart.AddDays(1); // Tuesday
        var repeatDate = weekStart.AddDays(3); // Thursday

        var reminderList = MakeList(familyId, "Errands");
        var reminderItemId = ListItemId.New();
        reminderList.AddItem(reminderItemId, ListItemName.Create("Call clinic"), null, null, DateTime.UtcNow);
        reminderList.SetItemTemporal(
            reminderItemId,
            null,
            reminderDate.ToDateTime(new TimeOnly(10, 30), DateTimeKind.Utc),
            null,
            DateTime.UtcNow);

        var repeatOnlyList = MakeList(familyId, "Chores");
        var repeatItemId = ListItemId.New();
        repeatOnlyList.AddItem(repeatItemId, ListItemName.Create("Water plants"), null, null, DateTime.UtcNow);
        repeatOnlyList.SetItemTemporal(repeatItemId, null, null, "Weekly:4", weekStart.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));

        TestLists.Add(db, reminderList, repeatOnlyList);
        await db.SaveAllAsync();

        var handler = BuildHandler(db);
        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        var tuesdayCell = result.SharedCells.Single(c => c.Date == reminderDate.ToString("yyyy-MM-dd"));
        tuesdayCell.ListItems.Should().ContainSingle(i => i.Title == "Call clinic");

        var thursdayCell = result.SharedCells.Single(c => c.Date == repeatDate.ToString("yyyy-MM-dd"));
        thursdayCell.ListItems.Should().ContainSingle(i => i.Title == "Water plants");
    }

    [Fact]
    public async Task Handle_CheckedTemporalListItem_RemainsProjectedInSharedCell()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId, (memberId, "Pat")));

        var weekStart = new DateOnly(2026, 3, 16);
        var dueDate = weekStart.AddDays(4);

        var list = MakeList(familyId, "Party");
        var itemId = ListItemId.New();
        list.AddItem(itemId, ListItemName.Create("Buy candles"), null, null, DateTime.UtcNow);
        list.SetItemTemporal(itemId, dueDate, null, null, DateTime.UtcNow);
        list.ToggleItem(itemId, null, DateTime.UtcNow);

        TestLists.Add(db, list);
        await db.SaveAllAsync();

        var handler = BuildHandler(db);
        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        var fridayCell = result.SharedCells.Single(c => c.Date == dueDate.ToString("yyyy-MM-dd"));
        fridayCell.ListItems.Should().ContainSingle(i => i.Title == "Buy candles" && i.Checked);
    }

    // ---- Routines ----

    [Fact]
    public async Task Handle_ActiveRoutine_AppearsInCells()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId, (memberId, "Alice")));
        db.Tasks().Set<Routine>().Add(MakeRoutine(familyId, "Morning Walk"));
        await db.SaveAllAsync();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, DateOnly.FromDateTime(DateTime.UtcNow), Guid.NewGuid()),
            CancellationToken.None);

        result.SharedCells.SelectMany(c => c.Routines).Should().Contain(r => r.Name == "Morning Walk");
        result.Members.First().Cells.SelectMany(c => c.Routines).Should().BeEmpty();
    }

    // ---- Response shape ----

    [Fact]
    public async Task Handle_WeekBoundaries_AreCorrect()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId));
        await db.SaveAllAsync();
        var handler = BuildHandler(db);

        var weekStart = new DateOnly(2026, 3, 16);
        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        result.WeekStart.Should().Be("2026-03-16");
        result.WeekEnd.Should().Be("2026-03-22");
    }

    [Fact]
    public async Task Handle_EmptyFamily_ReturnsMemberRowsWithEmptyCells()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId, (memberId, "Fred")));
        await db.SaveAllAsync();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, DateOnly.FromDateTime(DateTime.UtcNow), Guid.NewGuid()),
            CancellationToken.None);

        result.Members.Should().ContainSingle(m => m.Name == "Fred");
        result.Members.First().Cells.Should().AllSatisfy(c =>
        {
            c.Events.Should().BeEmpty();
            c.Tasks.Should().BeEmpty();
        });
    }

    // ---- Routine per-cell projection ----

    [Fact]
    public async Task Handle_ActiveRoutineOnSpecificDay_AppearsOnlyInMatchingCells()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId, (memberId, "Alice")));

        // Member-scoped routine that runs only on Wednesday
        var wednesdayRoutine = Routine.Create(
            RoutineId.New(), familyId,
            RoutineName.Create("Wednesday Task"),
            RoutineScope.Members,
            HexColor.From("#FF0000"),
            RoutineSchedule.Weekly(new[] { DayOfWeek.Wednesday }),
            new[] { memberId },
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        db.Tasks().Set<Routine>().Add(wednesdayRoutine);
        await db.SaveAllAsync();
        var handler = BuildHandler(db);

        // Week of Monday 16 March 2026 - Wednesday is 18 March
        var weekStart = new DateOnly(2026, 3, 16);
        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        var cells = result.Members.First().Cells;
        var wednesdayCell = cells.Single(c => DateOnly.ParseExact(c.Date, "yyyy-MM-dd").DayOfWeek == DayOfWeek.Wednesday);
        wednesdayCell.Routines.Should().ContainSingle(r => r.Name == "Wednesday Task");

        // All other days must be empty
        cells.Where(c => DateOnly.ParseExact(c.Date, "yyyy-MM-dd").DayOfWeek != DayOfWeek.Wednesday)
             .Should().AllSatisfy(c => c.Routines.Should().BeEmpty());
    }

    [Fact]
    public async Task Handle_NoRoutines_AllCellsHaveEmptyRoutinesCollection()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId, (memberId, "Bob")));
        await db.SaveAllAsync();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, DateOnly.FromDateTime(DateTime.UtcNow), Guid.NewGuid()),
            CancellationToken.None);

        result.Members.First().Cells.Should().AllSatisfy(c =>
            c.Routines.Should().NotBeNull().And.BeEmpty());
    }

    [Fact]
    public async Task Handle_RoutineContractFields_AllPresentInProjection()
    {
        // Regression: old types had cadence/status; new contract exposes kind/color/frequency/time/scope
        var db = CreateDb();
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId, (memberId, "Carol")));

        var routine = Routine.Create(
            RoutineId.New(), familyId,
            RoutineName.Create("Morning Walk"),
            RoutineScope.Household,
            HexColor.From("#3B82F6"),
            RoutineSchedule.Weekly(new[] { DayOfWeek.Monday }),
            null,
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        db.Tasks().Set<Routine>().Add(routine);
        await db.SaveAllAsync();
        var handler = BuildHandler(db);

        var weekStart = new DateOnly(2026, 3, 16); // Monday
        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        // Household routine goes to SharedCells, not member cells
        var mondaySharedCell = result.SharedCells.Single(c => DateOnly.ParseExact(c.Date, "yyyy-MM-dd").DayOfWeek == DayOfWeek.Monday);
        var item = mondaySharedCell.Routines.Should().ContainSingle().Which;

        item.Name.Should().Be("Morning Walk");
        item.Color.Should().Be("#3B82F6");
        item.Frequency.Should().NotBeNullOrEmpty(); // e.g. "Weekly"
        item.Scope.Should().NotBeNullOrEmpty();     // e.g. "Household"
    }

    [Fact]
    public async Task Handle_HouseholdRoutine_AppearsInSharedCellsAndNotInMemberCells()
    {
        // Regression: household routines must not be duplicated into every member row.
        // They must appear once in SharedCells and not at all in member cells.
        var db = CreateDb();
        var familyId = FamilyId.New();
        var member1 = MemberId.New();
        var member2 = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId, (member1, "Alice"), (member2, "Bob")));

        var householdRoutine = Routine.Create(
            RoutineId.New(), familyId,
            RoutineName.Create("Carmen"),
            RoutineScope.Household,
            HexColor.From("#FF8800"),
            RoutineSchedule.Weekly(new[] { DayOfWeek.Monday, DayOfWeek.Thursday },
                new TimeOnly(8, 30)),
            null,
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        db.Tasks().Set<Routine>().Add(householdRoutine);
        await db.SaveAllAsync();
        var handler = BuildHandler(db);

        var weekStart = new DateOnly(2026, 3, 16); // Week: Mon 16 – Sun 22 March
        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        // SharedCells must have Carmen on Monday and Thursday
        result.SharedCells.Single(c => DateOnly.ParseExact(c.Date, "yyyy-MM-dd").DayOfWeek == DayOfWeek.Monday)
              .Routines.Should().ContainSingle(r => r.Name == "Carmen");
        result.SharedCells.Single(c => DateOnly.ParseExact(c.Date, "yyyy-MM-dd").DayOfWeek == DayOfWeek.Thursday)
              .Routines.Should().ContainSingle(r => r.Name == "Carmen");

        // No member cell may contain Carmen
        result.Members.Should().AllSatisfy(m =>
            m.Cells.Should().AllSatisfy(c =>
                c.Routines.Should().NotContain(r => r.Name == "Carmen")));
    }

    // ---- Member ordering ----

    [Fact]
    public async Task Handle_MembersWithBirthDates_OrderedByBirthDateAscendingThenByName()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var family = Domain.Family.Family.Create(
            familyId, FamilyName.Create("Test Family"), null, DateTime.UtcNow);

        // Add in reverse expected order to confirm sorting is applied
        var olderMemberId = MemberId.New();
        family.AddMember(olderMemberId, MemberName.Create("Zara"), MemberRole.Create("Adult"),
            false, new DateOnly(1985, 6, 15), DateTime.UtcNow);

        var youngerMemberId = MemberId.New();
        family.AddMember(youngerMemberId, MemberName.Create("Alice"), MemberRole.Create("Adult"),
            false, new DateOnly(2000, 3, 1), DateTime.UtcNow);

        // No birthdate - falls after dated members, sorted alphabetically
        var noDobB = MemberId.New();
        family.AddMember(noDobB, MemberName.Create("Bob"), MemberRole.Create("Adult"),
            false, null, DateTime.UtcNow);

        var noDobA = MemberId.New();
        family.AddMember(noDobA, MemberName.Create("Anna"), MemberRole.Create("Adult"),
            false, null, DateTime.UtcNow);

        family.ClearDomainEvents();
        db.Set<Domain.Family.Family>().Add(family);
        await db.SaveAllAsync();
        var handler = BuildHandler(db);

        var weekStart = new DateOnly(2026, 3, 16);
        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        var names = result.Members.Select(m => m.Name).ToList();
        names.Should().Equal("Zara", "Alice", "Anna", "Bob");
    }

    [Fact]
    public async Task Handle_MembersWithoutBirthDates_OrderedAlphabetically()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var family = Domain.Family.Family.Create(
            familyId, FamilyName.Create("Test Family"), null, DateTime.UtcNow);

        family.AddMember(MemberId.New(), MemberName.Create("Zoe"), MemberRole.Create("Adult"),
            false, null, DateTime.UtcNow);
        family.AddMember(MemberId.New(), MemberName.Create("Aaron"), MemberRole.Create("Adult"),
            false, null, DateTime.UtcNow);
        family.AddMember(MemberId.New(), MemberName.Create("Mike"), MemberRole.Create("Adult"),
            false, null, DateTime.UtcNow);

        family.ClearDomainEvents();
        db.Set<Domain.Family.Family>().Add(family);
        await db.SaveAllAsync();
        var handler = BuildHandler(db);

        var weekStart = new DateOnly(2026, 3, 16);
        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        var names = result.Members.Select(m => m.Name).ToList();
        names.Should().Equal("Aaron", "Mike", "Zoe");
    }

    // ── Regression: ExternalCalendarConnection MemberId EF translation ───────
    //
    // GetWeeklyGrid used to throw:
    //   InvalidOperationException: The LINQ expression
    //   '@memberIds.Contains(... ExternalCalendarConnection ... .MemberId.Value)'
    //   could not be translated by EF Core / Npgsql.
    //
    // Root cause: the query expressed memberIds.Contains(c.MemberId.Value)
    // where c.MemberId has a value converter. EF cannot translate the .Value
    // property access inside the expression tree after applying the converter.
    // Fix: compare using strongly-typed MemberId values so EF applies the
    // converter correctly and emits a server-side IN clause.

    private static ExternalCalendarConnection MakeConnection(
        ExternalCalendarConnectionId connectionId,
        FamilyId familyId,
        MemberId memberId,
        DateTime now)
        => ExternalCalendarConnection.Connect(
            connectionId,
            familyId,
            memberId,
            ExternalCalendarProvider.Microsoft,
            "provider-account",
            "member@outlook.com",
            "Member Outlook",
            "common",
            now);

    private static ExternalCalendarFeed MakeFeed(
        ExternalCalendarConnectionId connectionId,
        DateTime now,
        bool selected = true)
        => ExternalCalendarFeed.Create(
            connectionId,
            "cal-1",
            "Calendar",
            isDefault: true,
            isSelected: selected,
            now);

    private static ExternalCalendarEntry MakeExternalEntry(
        ExternalCalendarConnectionId connectionId,
        Guid feedId,
        DateOnly date,
        DateTime now,
        string title = "External Event",
        string provider = ExternalCalendarProviderNames.Microsoft)
        => new()
        {
            Id = Guid.NewGuid(),
            ConnectionId = connectionId.Value,
            FeedId = feedId,
            Provider = provider,
            ProviderSensitivity = "normal",
            ExternalEventId = Guid.NewGuid().ToString(),
            Title = title,
            StartsAtUtc = date.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc),
            EndsAtUtc = date.ToDateTime(new TimeOnly(11, 0), DateTimeKind.Utc),
            IsAllDay = false,
            Status = "confirmed",
            IsDeleted = false,
            LastSeenAtUtc = now,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };

    [Fact]
    public async Task Handle_FamilyWithExternalCalendarConnections_DoesNotThrowEfTranslationException()
    {
        // Regression: memberIds.Contains(c.MemberId.Value) was not translatable.
        // Using strongly-typed MemberId set fixes the translation.
        var db = CreateDb();
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId, (memberId, "Alice")));

        var now = DateTime.UtcNow;
        var connectionId = ExternalCalendarConnectionId.New();
        var conn = MakeConnection(connectionId, familyId, memberId, now);
        TestCalendar.For(db).Set<ExternalCalendarConnection>().Add(conn);
        await db.SaveAllAsync();

        var handler = BuildHandler(db);

        var weekStart = new DateOnly(2026, 3, 16);
        var act = () => handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Handle_MemberWithExternalConnection_ExternalEntriesAppearAsReadOnly()
    {
        // External calendar entries for matching members must appear in the correct cell
        // and be flagged as read-only.
        var db = CreateDb();
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId, (memberId, "Alice")));

        var now = DateTime.UtcNow;
        var connectionId = ExternalCalendarConnectionId.New();
        var conn = MakeConnection(connectionId, familyId, memberId, now);
        var feed = MakeFeed(connectionId, now);
        TestCalendar.For(db).Set<ExternalCalendarConnection>().Add(conn);
        TestCalendar.For(db).Set<ExternalCalendarFeed>().Add(feed);

        var weekStart = new DateOnly(2026, 3, 16);
        var entryDate = weekStart.AddDays(2); // Wednesday
        TestCalendar.For(db).Set<ExternalCalendarEntry>().Add(
            MakeExternalEntry(connectionId, feed.Id, entryDate, now, "Dentist"));
        await db.SaveAllAsync();

        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        var wednesdayCell = result.Members.First().Cells
            .Single(c => c.Date == entryDate.ToString("yyyy-MM-dd"));
        var entry = wednesdayCell.Events
            .Should().ContainSingle(e => e.Title == "Dentist").Which;

        entry.IsReadOnly.Should().BeTrue();
        entry.Source.Should().Be("external_calendar");
        entry.ProviderLabel.Should().Be("Outlook");
    }

    [Fact]
    public async Task Handle_MultipleMembersWithMixedConnections_CorrectlyRoutesEntries()
    {
        // Multiple members — each member should only see their own external entries.
        var db = CreateDb();
        var familyId = FamilyId.New();
        var alice = MemberId.New();
        var bob = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId, (alice, "Alice"), (bob, "Bob")));

        var now = DateTime.UtcNow;
        var weekStart = new DateOnly(2026, 3, 16);
        var entryDate = weekStart.AddDays(1); // Tuesday

        // Alice has a connection + entry
        var aliceConnId = ExternalCalendarConnectionId.New();
        var aliceConn = MakeConnection(aliceConnId, familyId, alice, now);
        var aliceFeed = MakeFeed(aliceConnId, now);
        TestCalendar.For(db).Set<ExternalCalendarConnection>().Add(aliceConn);
        TestCalendar.For(db).Set<ExternalCalendarFeed>().Add(aliceFeed);
        TestCalendar.For(db).Set<ExternalCalendarEntry>().Add(
            MakeExternalEntry(aliceConnId, aliceFeed.Id, entryDate, now, "Alice's Meeting"));

        // Bob has a connection but NO entries
        var bobConnId = ExternalCalendarConnectionId.New();
        var bobConn = MakeConnection(bobConnId, familyId, bob, now);
        var bobFeed = MakeFeed(bobConnId, now);
        TestCalendar.For(db).Set<ExternalCalendarConnection>().Add(bobConn);
        TestCalendar.For(db).Set<ExternalCalendarFeed>().Add(bobFeed);

        await db.SaveAllAsync();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        var aliceRow = result.Members.Single(m => m.Name == "Alice");
        var bobRow = result.Members.Single(m => m.Name == "Bob");

        aliceRow.Cells.Single(c => c.Date == entryDate.ToString("yyyy-MM-dd"))
            .Events.Should().ContainSingle(e => e.Title == "Alice's Meeting");

        bobRow.Cells.Single(c => c.Date == entryDate.ToString("yyyy-MM-dd"))
            .Events.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_DisconnectedExternalConnection_EntriesAreExcluded()
    {
        // Disconnected connections must not have their feeds or entries included.
        var db = CreateDb();
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId, (memberId, "Alice")));

        var now = DateTime.UtcNow;
        var connectionId = ExternalCalendarConnectionId.New();
        var conn = MakeConnection(connectionId, familyId, memberId, now);

        // Disconnect the connection
        conn.Disconnect(now);
        conn.ClearDomainEvents();

        var feed = MakeFeed(connectionId, now);
        TestCalendar.For(db).Set<ExternalCalendarConnection>().Add(conn);
        TestCalendar.For(db).Set<ExternalCalendarFeed>().Add(feed);

        var weekStart = new DateOnly(2026, 3, 16);
        var entryDate = weekStart.AddDays(1);
        TestCalendar.For(db).Set<ExternalCalendarEntry>().Add(
            MakeExternalEntry(connectionId, feed.Id, entryDate, now, "Hidden Event"));
        await db.SaveAllAsync();

        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        result.Members.First().Cells
            .SelectMany(c => c.Events)
            .Should().NotContain(e => e.Title == "Hidden Event");
    }

    [Fact]
    public async Task Handle_UnselectedFeed_EntriesAreExcluded()
    {
        // Entries from feeds that are not selected must not appear.
        var db = CreateDb();
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        db.Set<Domain.Family.Family>().Add(MakeFamily(familyId, (memberId, "Alice")));

        var now = DateTime.UtcNow;
        var connectionId = ExternalCalendarConnectionId.New();
        var conn = MakeConnection(connectionId, familyId, memberId, now);
        // selected = false
        var feed = MakeFeed(connectionId, now, selected: false);
        TestCalendar.For(db).Set<ExternalCalendarConnection>().Add(conn);
        TestCalendar.For(db).Set<ExternalCalendarFeed>().Add(feed);

        var weekStart = new DateOnly(2026, 3, 16);
        var entryDate = weekStart.AddDays(1);
        TestCalendar.For(db).Set<ExternalCalendarEntry>().Add(
            MakeExternalEntry(connectionId, feed.Id, entryDate, now, "Unselected Feed Event"));
        await db.SaveAllAsync();

        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new GetWeeklyGridQuery(familyId.Value, weekStart, Guid.NewGuid()),
            CancellationToken.None);

        result.Members.First().Cells
            .SelectMany(c => c.Events)
            .Should().NotContain(e => e.Title == "Unselected Feed Event");
    }
}
