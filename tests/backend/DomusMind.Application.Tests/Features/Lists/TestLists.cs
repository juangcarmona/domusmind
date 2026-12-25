using System.Runtime.CompilerServices;
using DomusMind.Domain.Lists;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Lists;
using DomusMind.Modules.Lists.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Lists;

/// <summary>Gives a test's core in-memory context a companion Lists context, as production has two contexts.</summary>
internal static class TestLists
{
    private static readonly ConditionalWeakTable<DomusMindDbContext, ListsDbContext> Companions = new();

    public static TemporalListReader Reader(DomusMindDbContext core) => new(For(core));

    public static ListsDbContext For(DomusMindDbContext core) => Companions.GetValue(core, _ =>
        new ListsDbContext(new DbContextOptionsBuilder<ListsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options));

    public static void Add(DomusMindDbContext core, params SharedList[] lists)
    {
        var db = For(core);
        db.Set<SharedList>().AddRange(lists);
        db.SaveChanges();
    }
}
