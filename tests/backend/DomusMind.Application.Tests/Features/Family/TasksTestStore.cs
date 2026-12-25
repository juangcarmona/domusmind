using System.Runtime.CompilerServices;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Tasks.Contracts;
using DomusMind.Modules.Tasks.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Family;

/// <summary>Pairs a core in-memory context with the in-memory Tasks module context used by the same test.</summary>
internal static class TasksTestStore
{
    private static readonly ConditionalWeakTable<DomusMindDbContext, TasksDbContext> Stores = new();

    public static TasksDbContext Tasks(this DomusMindDbContext db) => Stores.GetValue(db, _ => new TasksDbContext(
        new DbContextOptionsBuilder<TasksDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options));

    public static ITaskReader TaskReader(this DomusMindDbContext db) => new TaskReader(db.Tasks());

    public static async Task SaveAllAsync(this DomusMindDbContext db)
    {
        await db.SaveChangesAsync();
        await db.Tasks().SaveChangesAsync();
        await DomusMind.Application.Tests.Features.Calendar.TestCalendar.For(db).SaveChangesAsync();
    }
}
