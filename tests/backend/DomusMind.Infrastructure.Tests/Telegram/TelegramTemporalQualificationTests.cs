using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Family;
using DomusMind.Domain.Shared;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramTemporalQualificationTests
{
    [TelegramPostgreSqlFact]
    public async Task ExplicitTaskPeriodExcludesUndatedWhileGeneralPendingReadRetainsThem()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); await TelegramAnswerHarness.CreateAsync(f);
        await using (var seed = f.OpenTasks())
        {
            seed.Set<HouseholdTask>().Add(HouseholdTask.Create(TaskId.New(), FamilyId.From(f.FamilyId), TaskTitle.Create("UNDATED-TASK-SENTINEL"),
                null, TaskSchedule.NoSchedule(), HexColor.From("#AABBCC"), f.Clock.Now.UtcDateTime)); await seed.SaveChangesAsync();
        }
        await using var db = f.Open();
        var grant = await db.Set<TelegramReadGrantRecord>().AsNoTracking().SingleAsync();
        await using var scope = f.Services.CreateAsyncScope();
        var access = await scope.ServiceProvider.GetRequiredService<TelegramReadAuthority>().AuthorizeAsync(grant.Id, null, default);
        Assert.NotNull(access); var context = scope.ServiceProvider.GetRequiredService<TelegramAudienceContext>();
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(f.Clock.Now, access.Scope.TimeZone).DateTime);
        var today = await context.ReadAsync(access, new TelegramQuestion("Tasks", day, day, false, false, null, HasExplicitPeriod: true), default);
        Assert.Contains(today.Rows, x => x.Title == "Tarea compartida");
        Assert.DoesNotContain(today.Rows, x => x.Title == "UNDATED-TASK-SENTINEL");
        var general = await context.ReadAsync(access, new TelegramQuestion("Tasks", day, day, false, false, null), default);
        Assert.Contains(general.Rows, x => x.Title == "UNDATED-TASK-SENTINEL");
    }
}
