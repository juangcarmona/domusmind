using DomusMind.Domain.Inbox;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Inbox.Persistence;

internal sealed class InboxDbContext(DbContextOptions<InboxDbContext> options) : DbContext(options)
{
    public const string Schema = "inbox";

    public DbSet<InboxItem> InboxItems => Set<InboxItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(InboxDbContext).Assembly);
    }
}
