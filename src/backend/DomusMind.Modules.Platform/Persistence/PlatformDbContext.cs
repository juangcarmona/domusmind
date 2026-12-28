using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Persistence;

/// <summary>
/// The Platform module DbContext (ADR-0023). It maps only the schema "platform" and keeps its own migrations
/// history table inside that schema.
/// </summary>
internal sealed class PlatformDbContext(DbContextOptions<PlatformDbContext> options) : DbContext(options)
{
    public const string Schema = "platform";

    public DbSet<WorkItem> WorkItems => Set<WorkItem>();
    public DbSet<PersonalAgentDraft> PersonalAgentDrafts => Set<PersonalAgentDraft>();

    public DbSet<WorkBudget> WorkBudgets => Set<WorkBudget>();

    public DbSet<WorkContribution> WorkContributions => Set<WorkContribution>();

    public DbSet<WorkTrigger> WorkTriggers => Set<WorkTrigger>();

    public DbSet<TriggerOccurrence> TriggerOccurrences => Set<TriggerOccurrence>();

    public DbSet<OperatorNotice> OperatorNotices => Set<OperatorNotice>();

    public DbSet<PlatformSetting> Settings => Set<PlatformSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PlatformDbContext).Assembly);
    }
}
