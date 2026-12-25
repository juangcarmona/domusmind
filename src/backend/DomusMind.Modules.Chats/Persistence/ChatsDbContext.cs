using DomusMind.Domain.Chats;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Chats.Persistence;

internal sealed class ChatsDbContext(DbContextOptions<ChatsDbContext> options) : DbContext(options)
{
    public const string Schema = "chats";

    public DbSet<ChatThread> Threads => Set<ChatThread>();
    public DbSet<ChatMessage> Messages => Set<ChatMessage>();
    public DbSet<AssistantProviderRouteRecord> AssistantProviderRoutes => Set<AssistantProviderRouteRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ChatsDbContext).Assembly);
    }
}
