using System.Collections.Concurrent;

namespace DomusMind.Infrastructure.Integrations.Telegram;

// The sole polling/key owner sends serially per bot. This does not control independent Herd sends.
public sealed class TelegramSendPacer(TimeProvider clock)
{
    private readonly ConcurrentDictionary<long, BotGate> _bots = new();
    public async Task<IDisposable> EnterAsync(long botId, long chatId, CancellationToken ct)
    {
        var gate = _bots.GetOrAdd(botId, _ => new BotGate());
        await gate.Semaphore.WaitAsync(ct);
        try
        {
            var due = gate.NextBotAt;
            if (gate.NextGroupAt.TryGetValue(chatId, out var groupAt) && groupAt > due) due = groupAt;
            var delay = due - clock.GetUtcNow();
            if (delay > TimeSpan.Zero) await Task.Delay(delay, clock, ct);
            return new Permit(gate, chatId, clock);
        }
        catch { gate.Semaphore.Release(); throw; }
    }
    private sealed class BotGate
    {
        public SemaphoreSlim Semaphore { get; } = new(1, 1);
        public DateTimeOffset NextBotAt { get; set; }
        public Dictionary<long, DateTimeOffset> NextGroupAt { get; } = [];
    }
    private sealed class Permit(BotGate gate, long chatId, TimeProvider clock) : IDisposable
    {
        private int _disposed;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
            var now = clock.GetUtcNow(); gate.NextBotAt = now.AddSeconds(1);
            gate.NextGroupAt[chatId] = now.AddSeconds(3); gate.Semaphore.Release();
        }
    }
}
