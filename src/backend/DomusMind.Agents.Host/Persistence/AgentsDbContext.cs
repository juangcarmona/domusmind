using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DomusMind.Agents.Host.Persistence;

/// <summary>The agents database (ADR-0017): the only database the host can reach. It holds run records and the skill store (ADR-0022 decision 9).</summary>
internal sealed class AgentsDbContext(DbContextOptions<AgentsDbContext> options) : DbContext(options)
{
    public DbSet<AgentRun> Runs => Set<AgentRun>();
    public DbSet<SkillRow> Skills => Set<SkillRow>();
    public DbSet<SkillVersionRow> SkillVersions => Set<SkillVersionRow>();
    public DbSet<SkillEventRow> SkillEvents => Set<SkillEventRow>();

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
        MapSkills(modelBuilder);
    }

    private static void MapSkills(ModelBuilder modelBuilder)
    {
        var skill = modelBuilder.Entity<SkillRow>();
        skill.ToTable("skills");
        skill.HasKey(s => s.Name);
        skill.Property(s => s.Name).HasColumnName("name").HasMaxLength(64);
        skill.Property(s => s.ActiveVersionId).HasColumnName("active_version_id");
        skill.HasOne<SkillVersionRow>().WithMany().HasForeignKey(s => s.ActiveVersionId).OnDelete(DeleteBehavior.Restrict);

        var version = modelBuilder.Entity<SkillVersionRow>();
        version.ToTable("skill_versions");
        version.HasKey(v => v.Id);
        version.Property(v => v.Id).HasColumnName("id").ValueGeneratedNever();
        version.Property(v => v.Skill).HasColumnName("skill").HasMaxLength(64).IsRequired();
        version.Property(v => v.Number).HasColumnName("number");
        version.Property(v => v.Format).HasColumnName("format").HasMaxLength(16).IsRequired();
        version.Property(v => v.Content).HasColumnName("content").IsRequired();
        version.Property(v => v.Sha256).HasColumnName("sha256").HasMaxLength(64).IsFixedLength().IsRequired();
        version.Property(v => v.Summary).HasColumnName("summary").HasMaxLength(500).IsRequired();
        version.Property(v => v.ProposerKind).HasColumnName("proposer_kind").HasMaxLength(32).IsRequired();
        version.Property(v => v.ProposerId).HasColumnName("proposer_id").HasMaxLength(64).IsRequired();
        version.Property(v => v.CreatedAt).HasColumnName("created_at");
        version.Property(v => v.State).HasColumnName("state").HasMaxLength(16).IsRequired();
        version.HasIndex(v => new { v.Skill, v.Number }).IsUnique().HasDatabaseName("ux_skill_versions_skill_number");
        version.HasIndex(v => v.Skill).IsUnique().HasFilter("state = 'ACTIVE'").HasDatabaseName("ux_skill_versions_one_active");
        version.HasOne<SkillRow>().WithMany().HasForeignKey(v => v.Skill).OnDelete(DeleteBehavior.Restrict);
        version.ToTable(t =>
        {
            t.HasCheckConstraint("ck_skill_versions_state", "state IN ('PROPOSED','WAITING','ACTIVE','RETIRED','REJECTED')");
            t.HasCheckConstraint("ck_skill_versions_format", "format IN ('markdown','json','yaml')");
            t.HasCheckConstraint("ck_skill_versions_number", "number > 0");
            t.HasCheckConstraint("ck_skill_versions_size", "char_length(content) BETWEEN 1 AND 16384");
            t.HasCheckConstraint("ck_skill_versions_digest", "sha256 = encode(sha256(convert_to(content, 'UTF8')), 'hex')");
        });

        var events = modelBuilder.Entity<SkillEventRow>();
        events.ToTable("skill_events");
        events.HasKey(e => e.Id);
        events.Property(e => e.Id).HasColumnName("id").ValueGeneratedNever();
        events.Property(e => e.VersionId).HasColumnName("version_id");
        events.Property(e => e.FromState).HasColumnName("from_state").HasMaxLength(16);
        events.Property(e => e.ToState).HasColumnName("to_state").HasMaxLength(16).IsRequired();
        events.Property(e => e.ActorKind).HasColumnName("actor_kind").HasMaxLength(32).IsRequired();
        events.Property(e => e.ActorId).HasColumnName("actor_id").HasMaxLength(64).IsRequired();
        events.Property(e => e.At).HasColumnName("at");
        events.Property(e => e.Sha256).HasColumnName("sha256").HasMaxLength(64).IsFixedLength().IsRequired();
        events.Property(e => e.ResultId).HasColumnName("result_id");
        events.HasIndex(e => new { e.VersionId, e.At }).HasDatabaseName("ix_skill_events_version");
        events.HasOne<SkillVersionRow>().WithMany().HasForeignKey(e => e.VersionId).OnDelete(DeleteBehavior.Restrict);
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
