using System.Runtime.CompilerServices;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Family.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests;

/// <summary>
/// Gives tests that hold a core context a companion Family context over the same database, so they can seed
/// and read households after the Family module moved to its own schema.
/// </summary>
internal static class FamilyTestAccess
{
    private static readonly ConditionalWeakTable<DomusMindDbContext, FamilyDbContext> Companions = new();

    private static FamilyDbContext Companion(DomusMindDbContext core) => Companions.GetValue(core, key =>
    {
        var connection = key.Database.IsNpgsql() ? key.Database.GetConnectionString() : null;
        if (!string.IsNullOrEmpty(connection))
            return new FamilyDbContext(FamilyPersistence.Options(connection));
        return new FamilyDbContext(new DbContextOptionsBuilder<FamilyDbContext>()
            .UseInMemoryDatabase("family-" + Guid.NewGuid()).Options);
    });

    extension(DomusMindDbContext core)
    {
        public DbSet<DomusMind.Domain.Family.Family> Families => Companion(core).Families;
        public FamilyDbContext FamilyContext => Companion(core);
        public Task<int> SaveFamiliesAsync(CancellationToken cancellationToken = default) =>
            Companion(core).SaveChangesAsync(cancellationToken);
    }
}
