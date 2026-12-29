using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using DomusMind.Modules.Tasks.Contracts;
using DomusMind.Modules.Tasks.Persistence;

namespace DomusMind.Application.Tests.Features.Family;

/// <summary>Pairs a core in-memory context with the in-memory Tasks module context used by the same test.</summary>
internal static class TasksTestStore
{
    private static readonly ConditionalWeakTable<DbContext, TasksDbContext> Stores = new();

    public static TasksDbContext Tasks(this DbContext db) => Stores.GetValue(db, _ => new TasksDbContext(
        new DbContextOptionsBuilder<TasksDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options));

    public static ITaskReader TaskReader(this DbContext db) => new TaskReader(db.Tasks(), new DomusMind.Application.Tests.Features.Tasks.StubHouseholdReader());

    public static async Task SaveAllAsync(this DbContext db)
    {
        await db.SaveChangesAsync();
        await db.Tasks().SaveChangesAsync();
        await DomusMind.Application.Tests.Features.Calendar.TestCalendar.For(db).SaveChangesAsync();
    }
}
