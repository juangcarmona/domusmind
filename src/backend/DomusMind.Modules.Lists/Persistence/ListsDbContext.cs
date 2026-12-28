using DomusMind.Domain.Lists;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Lists.Persistence;

internal sealed class ListsDbContext(DbContextOptions<ListsDbContext> options) : DbContext(options)
{
    public const string Schema = "lists";

    public DbSet<SharedList> SharedLists => Set<SharedList>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ListsDbContext).Assembly);
    }
}
