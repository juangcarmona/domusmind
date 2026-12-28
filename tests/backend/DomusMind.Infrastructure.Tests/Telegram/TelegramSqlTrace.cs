using System.Collections.Concurrent;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace DomusMind.Infrastructure.Tests.Telegram;

internal sealed class TelegramSqlTrace : DbCommandInterceptor
{
    public ConcurrentQueue<string> Readers { get; } = new();
    public Action<string>? BeforeRead { get; set; }
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
        CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken ct = default)
    {
        Readers.Enqueue(command.CommandText);
        BeforeRead?.Invoke(command.CommandText);
        return ValueTask.FromResult(result);
    }
}
