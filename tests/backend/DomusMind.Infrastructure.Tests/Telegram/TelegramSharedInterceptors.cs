using System.Collections.Concurrent;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace DomusMind.Infrastructure.Tests.Telegram;

/// <summary>
/// EF Core builds (and caches) its internal service provider, model and compiled queries per distinct set of
/// interceptor instances. Giving every fixture its own interceptor instances therefore rebuilt all of them for every
/// test. These three process-wide singletons keep the set constant and route each event to the interceptors that the
/// fixture owning the connection registered.
/// </summary>
internal static class TelegramSharedInterceptors
{
    private static readonly ConcurrentDictionary<string, IInterceptor[]> Routes = new();

    internal static IInterceptor[] Shared { get; } = [new Commands(), new Transactions(), new Saves()];

    // Npgsql drops the password from a live connection's string, so a context joined to another connection (a module
    // context on the core transaction) reports a different string than the one registered. Route without the password.
    private static string Key(string connection) =>
        new Npgsql.NpgsqlConnectionStringBuilder(connection) { Password = null }.ConnectionString;

    internal static void Register(string connection, params IInterceptor[] interceptors) => Routes[Key(connection)] = interceptors;
    internal static void Unregister(string connection) => Routes.TryRemove(Key(connection), out _);

    private static IEnumerable<T> For<T>(DbContext? context) where T : class
    {
        var connection = context?.Database.GetConnectionString();
        return connection is not null && Routes.TryGetValue(Key(connection), out var set) ? set.OfType<T>() : [];
    }

    private sealed class Commands : DbCommandInterceptor
    {
        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken ct = default)
        {
            foreach (var next in For<DbCommandInterceptor>(eventData.Context))
                result = await next.ReaderExecutingAsync(command, eventData, result, ct);
            return result;
        }
    }

    private sealed class Transactions : DbTransactionInterceptor
    {
        public override async Task TransactionCommittedAsync(DbTransaction transaction, TransactionEndEventData eventData,
            CancellationToken ct = default)
        {
            foreach (var next in For<DbTransactionInterceptor>(eventData.Context))
                await next.TransactionCommittedAsync(transaction, eventData, ct);
        }
    }

    private sealed class Saves : SaveChangesInterceptor
    {
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken ct = default)
        {
            foreach (var next in For<SaveChangesInterceptor>(eventData.Context))
                result = await next.SavingChangesAsync(eventData, result, ct);
            return result;
        }
    }
}
