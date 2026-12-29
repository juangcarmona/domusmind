using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Removals.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>Protects permanently removed personal agent identities across Core restores (ADR-0027).</summary>
internal sealed partial class PersonalAgentRetirement(
    ILogger<PersonalAgentRetirement> logger, IRemovalLedger? ledger = null)
{
    internal const string SourceKind = "personal-agent";
    internal const string RevisionKind = "personal-agent-revision";
    internal const string ExecutionKind = "personal-agent-execution";
    internal const string HouseholdExecutionKind = "personal-household-execution";

    public async Task<HashSet<Guid>?> ReadAsync(CancellationToken ct)
    {
        if (ledger is null) return null;
        try
        {
            var records = await ledger.ReadKindAsync(SourceKind, ct);
            var retired = new HashSet<Guid>();
            foreach (var record in records)
            {
                if (record.Retired && Guid.TryParseExact(record.SourceId, "D", out var id))
                    retired.Add(id);
            }

            return retired;
        }
        catch (Exception failure) when (failure is not OperationCanceledException)
        {
            LogUnavailable(logger);
            return null;
        }
    }

    public Task<bool?> IsRetiredAsync(Guid id, CancellationToken ct) => IsRetiredAsync(SourceKind, id, ct);

    public Task<bool?> IsRevisionRetiredAsync(Guid id, CancellationToken ct) => IsRetiredAsync(RevisionKind, id, ct);

    public Task<bool?> IsExecutionRetiredAsync(Guid id, CancellationToken ct) => IsRetiredAsync(ExecutionKind, id, ct);

    public Task<bool?> IsHouseholdExecutionRetiredAsync(Guid id, CancellationToken ct) => IsRetiredAsync(HouseholdExecutionKind, id, ct);

    private async Task<bool?> IsRetiredAsync(string kind, Guid id, CancellationToken ct)
    {
        if (ledger is null) return null;
        try
        {
            return (await ledger.ReadSourceAsync(kind, id.ToString("D"), ct)).Any(record => record.Retired);
        }
        catch (Exception failure) when (failure is not OperationCanceledException)
        {
            LogUnavailable(logger);
            return null;
        }
    }

    public Task<bool> RetireAsync(Guid id, CancellationToken ct) => RetireAsync(SourceKind, id, ct);

    public Task<bool> RetireRevisionAsync(Guid id, CancellationToken ct) => RetireAsync(RevisionKind, id, ct);

    public Task<bool> RetireExecutionAsync(Guid id, CancellationToken ct) => RetireAsync(ExecutionKind, id, ct);

    public Task<bool> RetireHouseholdExecutionAsync(Guid id, CancellationToken ct) => RetireAsync(HouseholdExecutionKind, id, ct);

    private async Task<bool> RetireAsync(string kind, Guid id, CancellationToken ct)
    {
        if (ledger is null) return false;
        try
        {
            var sourceId = id.ToString("D");
            if (!(await ledger.ReadSourceAsync(kind, sourceId, ct)).Any(record => record.Retired))
                await ledger.RecordAsync(new NewRemoval(kind, sourceId,
                    kind == SourceKind ? RemovalReasons.Deleted : RemovalReasons.Revoked, Retired: true), ct);
            return true;
        }
        catch (Exception failure) when (failure is not OperationCanceledException)
        {
            LogUnavailable(logger);
            return false;
        }
    }

    [LoggerMessage(EventId = 4810, Level = LogLevel.Warning,
        Message = "The removal ledger is unavailable; personal agent definitions and work stay closed.")]
    private static partial void LogUnavailable(ILogger logger);
}

internal sealed partial class PersonalAgentRetirementReconciliation(
    IServiceScopeFactory scopes, ILogger<PersonalAgentRetirementReconciliation> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var retirement = scope.ServiceProvider.GetRequiredService<PersonalAgentRetirement>();
        if (await retirement.ReadAsync(ct) is not { Count: > 0 } retired) return;

        try
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            var removed = await db.PersonalAgentDrafts.Where(draft => retired.Contains(draft.Id)).ExecuteDeleteAsync(ct);
            if (removed > 0) LogReconciled(logger, removed);
        }
        catch (Exception failure) when (failure is not OperationCanceledException)
        {
            LogCleanupFailed(logger);
        }
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;

    [LoggerMessage(EventId = 4811, Level = LogLevel.Information,
        Message = "Purged {Count} retired personal agent definitions after reconciling the removal ledger.")]
    private static partial void LogReconciled(ILogger logger, int count);

    [LoggerMessage(EventId = 4812, Level = LogLevel.Warning,
        Message = "Could not purge retired personal agent definitions. The live removal-ledger checks keep them closed.")]
    private static partial void LogCleanupFailed(ILogger logger);
}
