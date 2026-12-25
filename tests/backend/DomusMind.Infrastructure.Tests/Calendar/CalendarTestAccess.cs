using System.Runtime.CompilerServices;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Calendar.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests;

/// <summary>
/// Gives tests that hold a core context a companion Calendar context over the same database, so they can seed
/// and read Plans after the Calendar module moved to its own schema.
/// </summary>
internal static class CalendarTestAccess
{
    private static readonly ConditionalWeakTable<DomusMindDbContext, CalendarDbContext> Companions = new();

    private static CalendarDbContext Companion(DomusMindDbContext core) => Companions.GetValue(core, key =>
    {
        var connection = key.Database.IsNpgsql() ? key.Database.GetConnectionString() : null;
        if (!string.IsNullOrEmpty(connection))
            return new CalendarDbContext(CalendarPersistence.Options(connection));
        return new CalendarDbContext(new DbContextOptionsBuilder<CalendarDbContext>()
            .UseInMemoryDatabase("calendar-" + Guid.NewGuid()).Options);
    });

    extension(DomusMindDbContext core)
    {
        public DbSet<CalendarEvent> CalendarEvents => Companion(core).CalendarEvents;
        public DbSet<ExternalCalendarConnection> ExternalCalendarConnections => Companion(core).ExternalCalendarConnections;
        public CalendarDbContext CalendarContext => Companion(core);
        public Task<int> SaveCalendarAsync(CancellationToken cancellationToken = default) =>
            Companion(core).SaveChangesAsync(cancellationToken);
    }
}
