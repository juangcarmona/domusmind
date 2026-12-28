using System.Runtime.CompilerServices;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Lists;
using DomusMind.Modules.Lists.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Lists;

/// <summary>Gives a test's core in-memory context a companion Lists context, as production has two contexts.</summary>
internal static class TestLists
{
    private static readonly ConditionalWeakTable<DbContext, ListsDbContext> Companions = new();

    public static TemporalListReader Reader(DbContext core) => new(For(core));

    public static ListsDbContext For(DbContext core) => Companions.GetValue(core, _ =>
        new ListsDbContext(new DbContextOptionsBuilder<ListsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options));

    public static void Add(DbContext core, params SharedList[] lists)
    {
        var db = For(core);
        db.Set<SharedList>().AddRange(lists);
        db.SaveChanges();
    }
}
