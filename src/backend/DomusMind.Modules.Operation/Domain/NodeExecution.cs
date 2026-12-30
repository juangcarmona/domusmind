namespace DomusMind.Modules.Operation.Domain;

internal enum ExecutionState
{
    Queued,
    Claimed,
    Starting,
    Running,
    Succeeded,
    Failed,
    Refused,
    Cancelled,
    Unknown
}

/// <summary>One logical execution. Expired or uncertain execution is never returned to the launch queue.</summary>
internal sealed class NodeExecution
{
    public Guid Id { get; set; }
    public Guid RootWorkId { get; set; }
    public int RootGeneration { get; set; }
    public Guid OwnerId { get; set; }
    public Guid TargetNodeId { get; set; }
    public Guid ExecutorNodeId { get; set; }
    public string ProfileId { get; set; } = string.Empty;
    public string EngineVersion { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
    public string SpecificationDigest { get; set; } = string.Empty;
    public string Instruction { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset NotAfter { get; set; }
    public ExecutionState State { get; private set; }
    public long Generation { get; private set; }
    public DateTimeOffset? LeaseUntil { get; private set; }
    public bool StopRequested { get; private set; }
    public long LastSequence { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public bool ProcessStopped { get; private set; }
    public DateTimeOffset? StopConfirmedAt { get; private set; }
    public string? EvidenceJson { get; private set; }
    public string? Interpretation { get; private set; }
    public List<NodeExecutionProgress> Progress { get; private set; } = [];

    public bool IsTerminal => State is ExecutionState.Succeeded or ExecutionState.Failed or ExecutionState.Refused
        or ExecutionState.Cancelled or ExecutionState.Unknown;

    public ExecutionState EffectiveState(DateTimeOffset now) => IsTerminal || now < NotAfter && (LeaseUntil is null || now < LeaseUntil)
        ? State : State == ExecutionState.Queued ? ExecutionState.Refused : ExecutionState.Unknown;

    public bool Claim(DateTimeOffset now, TimeSpan lease)
    {
        if (State != ExecutionState.Queued || StopRequested || now >= NotAfter || lease <= TimeSpan.Zero)
        {
            return false;
        }

        Generation++;
        LeaseUntil = Bound(now + lease);
        State = ExecutionState.Claimed;
        return true;
    }

    public bool Renew(long generation, DateTimeOffset now, TimeSpan lease)
    {
        Expire(now);
        if (generation != Generation || IsTerminal || State == ExecutionState.Queued || StopRequested || lease <= TimeSpan.Zero)
        {
            return false;
        }

        LeaseUntil = Bound(now + lease);
        return true;
    }

    public void RequestStop(DateTimeOffset now)
    {
        if (IsTerminal) return;
        StopRequested = true;
        // Only Queued establishes that no node was given launch authority.
        if (State == ExecutionState.Queued)
        {
            State = ExecutionState.Cancelled;
            ProcessStopped = true;
            StopConfirmedAt = now;
            CompletedAt = now;
        }
    }

    public void Expire(DateTimeOffset now)
    {
        if (EffectiveState(now) == State) return;
        ProcessStopped = State == ExecutionState.Queued;
        if (ProcessStopped) StopConfirmedAt = now;
        State = State == ExecutionState.Queued ? ExecutionState.Refused : ExecutionState.Unknown;
        CompletedAt = now;
        StopRequested = true;
    }

    /// <summary>A later witnessed stop resolves process cleanup, never turns an uncertain run into successful work.</summary>
    public bool ReconcileStopped(long generation, DateTimeOffset receivedAt)
    {
        if (State != ExecutionState.Unknown || generation != Generation) return false;
        StopConfirmedAt ??= receivedAt;
        ProcessStopped = true;
        return true;
    }

    public bool Refuse(DateTimeOffset now)
    {
        if (State != ExecutionState.Queued) return false;
        State = ExecutionState.Refused;
        ProcessStopped = true;
        StopConfirmedAt = now;
        CompletedAt = now;
        return true;
    }

    public bool RefuseUndeliveredClaim(DateTimeOffset now)
    {
        if (State != ExecutionState.Claimed) return false;
        State = ExecutionState.Refused;
        ProcessStopped = true;
        StopConfirmedAt = now;
        CompletedAt = now;
        return true;
    }

    public void MarkUnknown(DateTimeOffset now)
    {
        if (IsTerminal) return;
        State = ExecutionState.Unknown;
        StopRequested = true;
        CompletedAt = now;
    }

    public bool AttachArtifact(long generation, string evidenceJson, string interpretation, DateTimeOffset now)
    {
        Expire(now);
        if (generation != Generation || Generation == 0) return false;
        if (EvidenceJson is not null)
            return EvidenceJson == evidenceJson && Interpretation == interpretation;
        if (IsTerminal || StopRequested || string.IsNullOrWhiteSpace(evidenceJson) || evidenceJson.Length > 32768
            || string.IsNullOrWhiteSpace(interpretation) || interpretation.Length > 16384) return false;
        EvidenceJson = evidenceJson;
        Interpretation = interpretation;
        return true;
    }

    public bool Record(long sequence, long generation, ExecutionState state, bool processStopped,
        DateTimeOffset observedAt, DateTimeOffset receivedAt)
    {
        Expire(receivedAt);
        // The wire/store event identity uses UTC microseconds; PostgreSQL cannot retain a 100 ns suffix.
        observedAt = new DateTimeOffset(observedAt.UtcTicks - observedAt.UtcTicks % 10, TimeSpan.Zero);
        if (generation != Generation || Generation == 0 || sequence < 1 || sequence > 128)
        {
            return false;
        }

        // A replay must match its original event, not merely have an old sequence number.
        if (sequence <= LastSequence)
        {
            return Progress.Any(p => p.Sequence == sequence && p.Generation == generation && p.State == state
                && p.ProcessStopped == processStopped && p.ObservedAt == observedAt);
        }

        if (IsTerminal || sequence != LastSequence + 1 || !CanFollow(state, processStopped)) return false;
        Progress.Add(new NodeExecutionProgress
        {
            ExecutionId = Id, Sequence = sequence, Generation = generation, State = state,
            ProcessStopped = processStopped, ObservedAt = observedAt, ReceivedAt = receivedAt.ToUniversalTime()
        });
        LastSequence = sequence;
        State = state;
        ProcessStopped = processStopped;
        if (processStopped) StopConfirmedAt = receivedAt;
        if (IsTerminal) CompletedAt = receivedAt;
        return true;
    }

    private bool CanFollow(ExecutionState next, bool stopped)
    {
        if (!Enum.IsDefined(next) || next is ExecutionState.Queued or ExecutionState.Claimed) return false;
        if (StopRequested && next is not (ExecutionState.Cancelled or ExecutionState.Unknown)) return false;
        return next switch
        {
            ExecutionState.Starting => !stopped && State == ExecutionState.Claimed,
            ExecutionState.Running => !stopped && State is ExecutionState.Claimed or ExecutionState.Starting or ExecutionState.Running,
            ExecutionState.Unknown => true,
            ExecutionState.Cancelled => stopped && StopRequested,
            ExecutionState.Refused => stopped && State == ExecutionState.Claimed,
            ExecutionState.Succeeded => stopped && EvidenceJson is not null && Interpretation is not null,
            ExecutionState.Failed => stopped,
            _ => false
        };
    }

    private DateTimeOffset Bound(DateTimeOffset value) => value < NotAfter ? value : NotAfter;
}

internal sealed class NodeExecutionProgress
{
    public Guid ExecutionId { get; set; }
    public long Sequence { get; set; }
    public long Generation { get; set; }
    public ExecutionState State { get; set; }
    public bool ProcessStopped { get; set; }
    public DateTimeOffset ObservedAt { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
}
