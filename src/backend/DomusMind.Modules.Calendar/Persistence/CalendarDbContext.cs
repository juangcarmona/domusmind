using DomusMind.Domain.Calendar;
using DomusMind.Domain.Calendar.ExternalConnections;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Calendar.Persistence;

internal sealed class CalendarDbContext(DbContextOptions<CalendarDbContext> options) : DbContext(options)
{
    public const string Schema = "calendar";

    public DbSet<CalendarEvent> CalendarEvents => Set<CalendarEvent>();

    public DbSet<TimelineNote> TimelineNotes => Set<TimelineNote>();

    public DbSet<CalendarSubscription> CalendarSubscriptions => Set<CalendarSubscription>();

    public DbSet<ExternalCalendarConnection> ExternalCalendarConnections => Set<ExternalCalendarConnection>();

    public DbSet<ExternalCalendarFeed> ExternalCalendarFeeds => Set<ExternalCalendarFeed>();

    public DbSet<ExternalCalendarEntry> ExternalCalendarEntries => Set<ExternalCalendarEntry>();

    public DbSet<ExternalCalendarOAuthTransaction> ExternalCalendarOAuthTransactions => Set<ExternalCalendarOAuthTransaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CalendarDbContext).Assembly);
    }

    /// <summary>
    /// Writes the encrypted MSAL token cache and granted scopes into the shadow properties
    /// of a tracked ExternalCalendarConnection before SaveChanges is called.
    /// </summary>
    public void SetExternalCalendarConnectionAuthMaterial(
        ExternalCalendarConnection connection,
        string encryptedTokenCache,
        string grantedScopes)
    {
        Entry(connection).Property<string?>("EncryptedRefreshToken").CurrentValue = encryptedTokenCache;
        Entry(connection).Property<string?>("GrantedScopes").CurrentValue = grantedScopes;
        Entry(connection).Property<string?>("CachedAccessToken").CurrentValue = null;
        Entry(connection).Property<DateTime?>("AccessTokenExpiresAtUtc").CurrentValue = null;
    }
}
