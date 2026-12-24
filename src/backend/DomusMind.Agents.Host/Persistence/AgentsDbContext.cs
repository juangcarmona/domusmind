using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DomusMind.Agents.Host.Persistence;

/// <summary>The agents database (ADR-0017): the only database the host can reach. It holds run records and nothing else.</summary>
internal sealed class AgentsDbContext(DbContextOptions<AgentsDbContext> options) : DbContext(options)
{
    public DbSet<AgentRun> Runs => Set<AgentRun>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var run = modelBuilder.Entity<AgentRun>();
        run.ToTable("runs");
        run.HasKey(r => new { r.ItemId, r.Generation });
        run.Property(r => r.ItemId).HasColumnName("item_id");
        run.Property(r => r.Generation).HasColumnName("generation");
        run.Property(r => r.Agent).HasColumnName("agent").HasMaxLength(64).IsRequired();
        run.Property(r => r.Status).HasColumnName("status").HasMaxLength(32).IsRequired();
        run.Property(r => r.StartedAt).HasColumnName("started_at");
        run.Property(r => r.FinishedAt).HasColumnName("finished_at");
        run.Property(r => r.Model).HasColumnName("model").HasMaxLength(128).IsRequired();
        run.Property(r => r.PromptTokens).HasColumnName("prompt_tokens");
        run.Property(r => r.CompletionTokens).HasColumnName("completion_tokens");
        run.ToTable(t => t.HasCheckConstraint(
            "ck_runs_status", "status IN ('running','completed','failed','lease_lost','cancelled')"));
    }
}

/// <summary>Design-time factory for <c>dotnet ef</c>. It reads AGENTS_DESIGN_CONNECTION and falls back to a local placeholder.</summary>
internal sealed class AgentsDbContextFactory : IDesignTimeDbContextFactory<AgentsDbContext>
{
    public AgentsDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<AgentsDbContext>()
            .UseNpgsql(
                Environment.GetEnvironmentVariable("AGENTS_DESIGN_CONNECTION") ?? "Host=localhost;Database=agents",
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory"))
            .Options);
}
