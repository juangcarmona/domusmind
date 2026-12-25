using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Calendar.Persistence;

internal static class CalendarPersistence
{
    public static void Configure(DbContextOptionsBuilder options, string? connectionString) =>
        options.UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable("__EFMigrationsHistory", CalendarDbContext.Schema));

    public static DbContextOptions<CalendarDbContext> Options(string? connectionString)
    {
        var builder = new DbContextOptionsBuilder<CalendarDbContext>();
        Configure(builder, connectionString);
        return builder.Options;
    }
}
