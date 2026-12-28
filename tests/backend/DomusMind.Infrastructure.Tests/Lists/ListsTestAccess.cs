using System.Runtime.CompilerServices;
using DomusMind.Domain.Lists;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Lists.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests;

/// <summary>
/// Gives tests that hold a core context a companion Lists context over the same database, so they can seed
/// and read lists after the Lists module moved to its own schema.
/// </summary>
internal static class ListsTestAccess
{
    private static readonly ConditionalWeakTable<DomusMindDbContext, ListsDbContext> Companions = new();

    private static ListsDbContext Companion(DomusMindDbContext core) => Companions.GetValue(core, key =>
    {
        var connection = key.Database.IsNpgsql() ? key.Database.GetConnectionString() : null;
        if (!string.IsNullOrEmpty(connection))
            return new ListsDbContext(ListsPersistence.Options(connection));
        return new ListsDbContext(new DbContextOptionsBuilder<ListsDbContext>()
            .UseInMemoryDatabase("lists-" + Guid.NewGuid()).Options);
    });

    extension(DomusMindDbContext core)
    {
        public DbSet<SharedList> Lists => Companion(core).SharedLists;
        public ListsDbContext ListsContext => Companion(core);
        public Task<int> SaveListsAsync(CancellationToken cancellationToken = default) =>
            Companion(core).SaveChangesAsync(cancellationToken);
    }
}
