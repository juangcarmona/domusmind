namespace DomusMind.Modules.Platform.Persistence;

/// <summary>Identifier of a work trigger (ADR-0010).</summary>
internal readonly record struct TriggerId(Guid Value)
{
    public static TriggerId New() => new(Guid.NewGuid());
}

/// <summary>Identifier of one occurrence of a trigger (ADR-0010).</summary>
internal readonly record struct OccurrenceId(Guid Value)
{
    public static OccurrenceId New() => new(Guid.NewGuid());
}

/// <summary>
/// A schedule that starts one supported agent job (TERM-WORK-TRIGGER, LC-WORK-TRIGGER). It starts disabled and a change
/// disables it again. It never grants anything: source, execution and publication are three separate flags.
/// <see cref="Revision"/> moves on every change and guards concurrent writers; <see cref="DefinitionRevision"/> moves only
/// when what or when it runs changes, which invalidates work authorised under the old definition.
/// </summary>
internal sealed class WorkTrigger
{
    public TriggerId Id { get; set; }
    public Guid HouseholdId { get; set; }
    public string Job { get; set; } = string.Empty;
    public string SourceModule { get; set; } = string.Empty;
    public string SourceRecordId { get; set; } = string.Empty;
    public TimeOnly AtLocal { get; set; }

    /// <summary>One optional local time per weekday, Sunday first. Null preserves a daily trigger.</summary>
    public TimeOnly?[]? WeeklyAtLocal { get; set; }
    public string? Assignment { get; set; }
    public string TimeZoneId { get; set; } = string.Empty;
    public string State { get; set; } = TriggerStates.Disabled;
    public long Revision { get; set; }
    public long DefinitionRevision { get; set; }
    public Guid OwnerId { get; set; }
    public Guid? PreviousOwnerId { get; set; }
    public bool SourceGranted { get; set; }
    public bool ExecutionGranted { get; set; }
    public bool PublicationGranted { get; set; }

    /// <summary>The latest local date whose slot was handled. A slot on or before it is never created again.</summary>
    public DateOnly? LocalDateFence { get; set; }
    public DateTimeOffset? EnabledAt { get; set; }

    /// <summary>The source version the last scheduled summary covered. Null before the first one.</summary>
    public string? SummarisedVersion { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public bool IsRemoved => State == TriggerStates.Removed;

    public bool Enable(DateTimeOffset now)
    {
        if (State != TriggerStates.Disabled) return false;
        State = TriggerStates.Enabled;
        EnabledAt = now;
        return Touch(now);
    }

    public bool Pause(DateTimeOffset now)
    {
        if (State != TriggerStates.Enabled) return false;
        State = TriggerStates.Paused;
        return Touch(now);
    }

    public bool Resume(DateTimeOffset now)
    {
        if (State != TriggerStates.Paused) return false;
        State = TriggerStates.Enabled;
        EnabledAt = now; // what fell due while paused is not run late
        return Touch(now);
    }

    public bool Remove(DateTimeOffset now)
    {
        if (IsRemoved) return false;
        State = TriggerStates.Removed;
        return Touch(now);
    }

    /// <summary>Changes what or when it runs: the trigger is disabled again and pending work of the old definition is invalid (LC-WORK-TRIGGER CHANGE).</summary>
    public bool Change(TimeOnly atLocal, string timeZoneId, string sourceRecordId, DateTimeOffset now)
    {
        if (IsRemoved) return false;
        AtLocal = atLocal;
        TimeZoneId = timeZoneId;
        SourceRecordId = sourceRecordId;
        State = TriggerStates.Disabled;
        EnabledAt = null;
        DefinitionRevision++;
        return Touch(now);
    }

    public bool SetGrants(bool? source, bool? execution, bool? publication, DateTimeOffset now)
    {
        if (IsRemoved) return false;
        SourceGranted = source ?? SourceGranted;
        ExecutionGranted = execution ?? ExecutionGranted;
        PublicationGranted = publication ?? PublicationGranted;
        return Touch(now);
    }

    /// <summary>Moves ownership of future occurrences to another member. The previous owner is kept for one rollback; no occurrence changes.</summary>
    public bool TransferTo(Guid newOwner, DateTimeOffset now)
    {
        if (IsRemoved || newOwner == Guid.Empty || newOwner == OwnerId) return false;
        PreviousOwnerId = OwnerId;
        OwnerId = newOwner;
        return Touch(now);
    }

    public bool RollbackOwner(DateTimeOffset now)
    {
        if (IsRemoved || PreviousOwnerId is not { } previous) return false;
        OwnerId = previous;
        PreviousOwnerId = null;
        return Touch(now);
    }

    private bool Touch(DateTimeOffset now)
    {
        Revision++;
        UpdatedAt = now;
        return true;
    }
}

internal static class TriggerStates
{
    public const string Disabled = "disabled";
    public const string Enabled = "enabled";
    public const string Paused = "paused";
    public const string Removed = "removed";
}

/// <summary>The supported jobs and sources. A trigger accepts nothing else: it cannot run arbitrary commands (FR-WORK-TRIGGERS).</summary>
internal static class TriggerJobs
{
    public const string SourceChangeSummary = "source-change-summary";
    public const string RecurringAgenda = "recurring-agenda";
    public const string AgendaSource = "agenda";

    public static bool IsSupported(string job, string sourceModule) =>
        job == SourceChangeSummary && sourceModule == AgendaSource;
}
