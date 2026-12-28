using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace DomusMind.Tests.Shared;

public sealed record CapturedLog(
    string Category,
    LogLevel Level,
    EventId EventId,
    string Message,
    IReadOnlyDictionary<string, object?> State,
    string? ExceptionText);

/// <summary>Captures every log entry, including state values and any attached exception text.</summary>
public sealed class CapturingLoggerProvider : ILoggerProvider
{
    private readonly ConcurrentQueue<CapturedLog> _entries = new();

    public Action<CapturedLog>? OnEntry { get; set; }

    public IReadOnlyList<CapturedLog> Entries => _entries.ToArray();

    public ILogger CreateLogger(string categoryName) => new CapturingLogger(categoryName, this);

    public void Dispose()
    {
    }

    /// <summary>All text that a log reader could see, flattened for marker assertions.</summary>
    public string AllText() => string.Join(
        "\n",
        Entries.Select(e => $"{e.Message}|{string.Join(",", e.State.Select(p => $"{p.Key}={p.Value}"))}|{e.ExceptionText}"));

    private sealed class CapturingLogger(string category, CapturingLoggerProvider owner) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var values = new Dictionary<string, object?>();
            if (state is IEnumerable<KeyValuePair<string, object?>> pairs)
            {
                foreach (var pair in pairs)
                {
                    values[pair.Key] = pair.Value;
                }
            }

            var entry = new CapturedLog(category, logLevel, eventId, formatter(state, exception), values, exception?.ToString());
            owner._entries.Enqueue(entry);
            owner.OnEntry?.Invoke(entry);
        }
    }
}

/// <summary>Captures every activity from every source, with its tags.</summary>
public sealed class CapturingActivityListener : IDisposable
{
    private readonly ConcurrentQueue<Activity> _activities = new();
    private readonly ActivityListener _listener;

    public CapturingActivityListener()
    {
        _listener = new ActivityListener
        {
            ShouldListenTo = _ => true,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = a => _activities.Enqueue(a),
        };
        ActivitySource.AddActivityListener(_listener);
    }

    public string AllText() => string.Join(
        "\n",
        _activities.Select(a => $"{a.DisplayName}|{string.Join(",", a.TagObjects.Select(t => $"{t.Key}={t.Value}"))}|{string.Join(",", a.Events.Select(e => e.Name))}"));

    public void Dispose() => _listener.Dispose();
}
