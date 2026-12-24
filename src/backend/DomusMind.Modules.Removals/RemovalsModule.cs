using DomusMind.Modules.Removals.Contracts;
using DomusMind.Modules.Removals.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace DomusMind.Modules.Removals;

/// <summary>Composition entry point of the Removals module (ADR-0023, ADR-0027): the only public entry point of the implementation assembly.</summary>
public static class RemovalsModule
{
    public const string ConnectionName = "removals";

    /// <summary>
    /// Registers the ledger DbContext (schema "removals") on the connection "removals". The ledger never lives in the core
    /// database (ADR-0027 decision 1), so a connection that names the core database is refused at composition.
    /// </summary>
    public static IServiceCollection AddRemovalsModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionName);
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("The removal ledger needs the connection string 'removals' (a database of its own, ADR-0027).");
        if (SameDatabase(connectionString, configuration.GetConnectionString("domusmind")))
            throw new InvalidOperationException("The 'removals' connection names the core database; the removal ledger must live in its own database (ADR-0027).");

        services.TryAddSingleton(TimeProvider.System);
        services.AddDbContext<RemovalsDbContext>(options => RemovalsPersistence.Configure(options, connectionString));
        services.AddScoped<IRemovalLedger, RemovalLedger>();
        return services;
    }

    /// <summary>Applies the ledger migrations.</summary>
    public static async Task MigrateRemovalsAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RemovalsDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }

    private static bool SameDatabase(string ledger, string? core)
    {
        if (string.IsNullOrWhiteSpace(core)) return false;
        var a = new NpgsqlConnectionStringBuilder(ledger);
        var b = new NpgsqlConnectionStringBuilder(core);
        return string.Equals(a.Host, b.Host, StringComparison.OrdinalIgnoreCase)
            && a.Port == b.Port
            && string.Equals(a.Database, b.Database, StringComparison.Ordinal);
    }
}
