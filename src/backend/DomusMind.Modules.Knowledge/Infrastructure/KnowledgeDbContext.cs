using DomusMind.Modules.Knowledge.Domain;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Knowledge.Infrastructure;

/// <summary>The Knowledge module DbContext (ADR-0021, ADR-0023). It maps only the schema "knowledge" and keeps its migrations history inside it.</summary>
internal sealed class KnowledgeDbContext(DbContextOptions<KnowledgeDbContext> options) : DbContext(options)
{
    public const string Schema = "knowledge";

    public DbSet<KnowledgeSource> Sources => Set<KnowledgeSource>();
    public DbSet<Passage> Passages => Set<Passage>();
    public DbSet<MemoryEntry> MemoryEntries => Set<MemoryEntry>();
    public DbSet<Handoff> Handoffs => Set<Handoff>();
    public DbSet<HandoffEntry> HandoffEntries => Set<HandoffEntry>();
    public DbSet<HandoffReceipt> HandoffReceipts => Set<HandoffReceipt>();
    public DbSet<ReconciliationState> Reconciliation => Set<ReconciliationState>();
    public DbSet<IndexEmbeddingProfile> IndexProfile => Set<IndexEmbeddingProfile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.HasPostgresExtension("vector");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(KnowledgeDbContext).Assembly);
    }
}
