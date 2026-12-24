using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Languages.Persistence;

/// <summary>
/// The Languages module DbContext (ADR-0023). It maps only the schema "languages" and keeps its own
/// migrations history table inside that schema.
/// </summary>
internal sealed class LanguagesDbContext(DbContextOptions<LanguagesDbContext> options) : DbContext(options)
{
    public const string Schema = "languages";

    public DbSet<SupportedLanguage> SupportedLanguages => Set<SupportedLanguage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LanguagesDbContext).Assembly);
    }
}
