using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>One node connection, one execution, and at most one outstanding model response.</summary>
internal sealed class LauncherControl(ExecutionChannel channel, LocalExecutionMessage start, ExecutionLeaseWindow lease,
    CancellationTokenSource execution)
{
    private TaskCompletionSource<LocalModelReply>? _pending;
    private int _pendingId;
    private int _stopRequested;
    internal bool StopRequested => Volatile.Read(ref _stopRequested) != 0;

    internal Task SendAsync(string kind, CancellationToken ct, string? body = null, int? callId = null,
        bool? stopped = null, string? state = null) => channel.WriteAsync(JsonSerializer.SerializeToUtf8Bytes(
            new LocalExecutionMessage(NodeExecutionProtocol.Version, kind, start.ExecutionId, start.Generation,
                start.Profile, CallId: callId, Body: body, ProcessStopped: stopped, State: state),
            LocalExecutionJson.Default.LocalExecutionMessage), ct);

    internal async Task<LocalModelReply> ForwardAsync(int callId, string body, CancellationToken ct)
    {
        if (!lease.IsLive || execution.IsCancellationRequested) throw new OperationCanceledException(ct);
        var completion = new TaskCompletionSource<LocalModelReply>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (Interlocked.CompareExchange(ref _pending, completion, null) is not null)
            throw new InvalidOperationException("Only one model call may be outstanding.");
        Volatile.Write(ref _pendingId, callId);
        try
        {
            await SendAsync("model-request", ct, body, callId);
            return await completion.Task.WaitAsync(ct);
        }
        finally { Interlocked.CompareExchange(ref _pending, null, completion); }
    }

    internal async Task ReadAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var bytes = await channel.ReadAsync(ct) ?? throw new IOException("Node connection was lost.");
                var message = JsonSerializer.Deserialize(bytes, LocalExecutionJson.Default.LocalExecutionMessage);
                if (message is null || (message.Version != start.Version || message.Profile != start.Profile) || message.ExecutionId != start.ExecutionId
                    || message.Generation != start.Generation || message.Question is not null || message.Evidence is not null
                    || message.SpecificationDigest is not null || message.Ready is not null || message.ProcessStopped is not null
                    || message.State is not null) throw new InvalidDataException("Control identity or shape differs.");
                switch (message.Kind)
                {
                    case "renew" when message.LeaseMilliseconds is > 0 and <= NodeExecutionProtocol.LeaseSeconds * 1000
                        && message.Body is null && message.CallId is null && message.StatusCode is null:
                        if (!lease.TryRenew(TimeSpan.FromMilliseconds(message.LeaseMilliseconds.Value)))
                            throw new IOException("A late lease cannot revive this execution.");
                        break;
                    case "stop" when message.Body is null && message.CallId is null && message.StatusCode is null && message.LeaseMilliseconds is null:
                        Interlocked.Exchange(ref _stopRequested, 1);
                        execution.Cancel();
                        return;
                    case "model-response" when message.CallId == Volatile.Read(ref _pendingId) && message.StatusCode is >= 100 and <= 599
                        && message.Body is { Length: <= 131072 } && message.LeaseMilliseconds is null:
                        if (Volatile.Read(ref _pending)?.TrySetResult(new(message.StatusCode.Value, message.Body)) != true)
                            throw new InvalidDataException("Model reply is not outstanding.");
                        break;
                    default: throw new InvalidDataException("Unsupported control message.");
                }
            }
        }
        finally { execution.Cancel(); }
    }
}
