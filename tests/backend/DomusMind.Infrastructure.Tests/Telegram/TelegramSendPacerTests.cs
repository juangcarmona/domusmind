using System.Diagnostics;
using DomusMind.Infrastructure.Integrations.Telegram;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramSendPacerTests
{
    [Fact]
    public async Task OneBotHasOneOutstandingPermitAndGroupCooldownSurvivesAQueuedCancellation()
    {
        var pacer = new TelegramSendPacer(TimeProvider.System);
        using var first = await pacer.EnterAsync(1, -100, default);
        using var cancelled = new CancellationTokenSource();
        var blocked = pacer.EnterAsync(1, -100, cancelled.Token); Assert.False(blocked.IsCompleted);
        cancelled.Cancel(); await Assert.ThrowsAnyAsync<OperationCanceledException>(() => blocked);
        var next = pacer.EnterAsync(1, -100, default); Assert.False(next.IsCompleted);
        // Independent bots do not borrow one another's transport permits.
        using (await pacer.EnterAsync(2, -100, default)) { }
        var started = Stopwatch.GetTimestamp(); first.Dispose();
        using var permit = await next.WaitAsync(TimeSpan.FromSeconds(8));
        Assert.True(Stopwatch.GetElapsedTime(started) >= TimeSpan.FromSeconds(2.8));
    }
}
