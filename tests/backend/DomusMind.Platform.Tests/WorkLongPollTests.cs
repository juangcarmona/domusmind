using System.Diagnostics;
using DomusMind.Modules.Platform.Queue;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DomusMind.Platform.Tests;

[Collection(PlatformCollection.Name)]
public sealed class WorkLongPollTests(PlatformDatabase database)
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(20);

    private static async Task<WorkListener> StartListenerAsync(PlatformHarness h)
    {
        var listener = h.Provider.GetRequiredService<WorkListener>();
        await listener.StartAsync(CancellationToken.None);
        await Eventually(() => Task.FromResult(listener.IsListening), "the LISTEN connection to open");
        return listener;
    }

    private static async Task Eventually(Func<Task<bool>> condition, string what)
    {
        var deadline = Stopwatch.StartNew();
        while (deadline.Elapsed < TimeSpan.FromSeconds(10))
        {
            if (await condition()) return;
            await Task.Delay(50);
        }

        throw new TimeoutException($"Timed out waiting for {what}.");
    }

    [Fact]
    public async Task A_notification_wakes_a_long_poll_waiter_in_under_a_second()
    {
        await using var h = await PlatformHarness.CreateAsync(database, configure: o => o.PollInterval = TimeSpan.FromSeconds(30));
        var listener = await StartListenerAsync(h);
        var poll = h.Provider.GetRequiredService<WorkLongPoll>();

        var waiting = poll.ClaimAsync("host-1", Wait, CancellationToken.None);
        await Task.Delay(300);
        waiting.IsCompleted.Should().BeFalse("nothing is queued yet");
        var enqueued = Stopwatch.StartNew();
        var id = await h.EnqueueAsync();
        var lease = await waiting.WaitAsync(TimeSpan.FromSeconds(5));
        enqueued.Stop();

        lease.Should().NotBeNull();
        lease!.Id.Should().Be(id);
        enqueued.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(1), "NOTIFY, not the 30 s polling fallback, woke the waiter");
        await listener.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task A_long_poll_returns_the_item_at_once_when_work_is_already_queued()
    {
        await using var h = await PlatformHarness.CreateAsync(database);
        var id = await h.EnqueueAsync();
        var poll = h.Provider.GetRequiredService<WorkLongPoll>();

        var watch = Stopwatch.StartNew();
        var lease = await poll.ClaimAsync("host-1", Wait, CancellationToken.None);

        lease!.Id.Should().Be(id);
        watch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task An_empty_long_poll_returns_nothing_after_the_wait()
    {
        await using var h = await PlatformHarness.CreateAsync(database);
        var listener = await StartListenerAsync(h);
        var poll = h.Provider.GetRequiredService<WorkLongPoll>();

        var watch = Stopwatch.StartNew();
        var lease = await poll.ClaimAsync("host-1", TimeSpan.FromMilliseconds(700), CancellationToken.None);
        watch.Stop();

        lease.Should().BeNull();
        watch.Elapsed.Should().BeGreaterThan(TimeSpan.FromMilliseconds(600)).And.BeLessThan(TimeSpan.FromSeconds(3));
        await listener.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task Without_a_listener_the_polling_fallback_still_finds_new_work()
    {
        await using var h = await PlatformHarness.CreateAsync(database, configure: o => o.PollInterval = TimeSpan.FromMilliseconds(200));
        var poll = h.Provider.GetRequiredService<WorkLongPoll>();

        var waiting = poll.ClaimAsync("host-1", Wait, CancellationToken.None);
        await Task.Delay(300);
        var id = await h.EnqueueAsync();

        (await waiting.WaitAsync(TimeSpan.FromSeconds(5)))!.Id.Should().Be(id);
    }

    [Fact]
    public async Task A_cancelled_long_poll_stops_without_claiming()
    {
        await using var h = await PlatformHarness.CreateAsync(database);
        var poll = h.Provider.GetRequiredService<WorkLongPoll>();
        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

        var act = () => poll.ClaimAsync("host-1", Wait, cancel.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task The_listener_reconnects_after_its_connection_is_cut_and_still_wakes_waiters()
    {
        await using var h = await PlatformHarness.CreateAsync(database, configure: o =>
        {
            o.PollInterval = TimeSpan.FromSeconds(30);
            o.ListenerRetryMin = TimeSpan.FromMilliseconds(100);
        });
        var listener = await StartListenerAsync(h);
        var poll = h.Provider.GetRequiredService<WorkLongPoll>();

        await TerminateListenerBackendsAsync(h.ConnectionString);
        await Eventually(() => Task.FromResult(!listener.IsListening), "the listener to notice the cut");
        await Eventually(() => Task.FromResult(listener.IsListening), "the listener to reconnect");

        var waiting = poll.ClaimAsync("host-1", Wait, CancellationToken.None);
        await Task.Delay(300);
        var enqueued = Stopwatch.StartNew();
        var id = await h.EnqueueAsync();
        var lease = await waiting.WaitAsync(TimeSpan.FromSeconds(5));

        lease!.Id.Should().Be(id);
        enqueued.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(1));
        await listener.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task Work_queued_while_the_listener_was_down_is_found_after_it_reconnects()
    {
        await using var h = await PlatformHarness.CreateAsync(database, configure: o =>
        {
            o.PollInterval = TimeSpan.FromSeconds(30);
            o.ListenerRetryMin = TimeSpan.FromMilliseconds(100);
        });
        var listener = await StartListenerAsync(h);
        var poll = h.Provider.GetRequiredService<WorkLongPoll>();
        var waiting = poll.ClaimAsync("host-1", Wait, CancellationToken.None);
        await Task.Delay(300);

        await TerminateListenerBackendsAsync(h.ConnectionString);
        var id = await h.EnqueueAsync();

        (await waiting.WaitAsync(TimeSpan.FromSeconds(5)))!.Id.Should().Be(id, "reconnecting wakes every waiter");
        await listener.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task The_reaper_requeues_expired_work_in_the_background_and_wakes_a_waiter()
    {
        await using var h = await PlatformHarness.CreateAsync(database, configure: o =>
        {
            o.LeaseDuration = TimeSpan.FromMilliseconds(400);
            o.ReaperInterval = TimeSpan.FromMilliseconds(100);
            o.PollInterval = TimeSpan.FromSeconds(30);
        });
        var listener = await StartListenerAsync(h);
        var reaper = h.Provider.GetServices<Microsoft.Extensions.Hosting.IHostedService>().OfType<WorkReaper>().Single();
        await reaper.StartAsync(CancellationToken.None);
        var id = await h.EnqueueAsync();
        var first = (await h.ClaimAsync("host-1"))!;
        var poll = h.Provider.GetRequiredService<WorkLongPoll>();

        var second = await poll.ClaimAsync("host-2", Wait, CancellationToken.None);

        second!.Id.Should().Be(id);
        second.Generation.Should().Be(first.Generation + 1);
        await reaper.StopAsync(CancellationToken.None);
        await listener.StopAsync(CancellationToken.None);
    }

    private static async Task TerminateListenerBackendsAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT count(pg_terminate_backend(pid)) FROM pg_stat_activity WHERE application_name = 'domusmind-platform-listener'", connection);
        ((long)(await command.ExecuteScalarAsync())!).Should().BeGreaterThan(0, "the listener holds one connection named for it");
    }
}
