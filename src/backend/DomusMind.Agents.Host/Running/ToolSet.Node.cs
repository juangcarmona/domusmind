using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Agents.Host.Core;

namespace DomusMind.Agents.Host.Running;

internal static partial class ToolSet
{
    private static async Task<string> ReadNodeAsync(ClaimWorkResponse claim, CoreClient core, AgentsHostOptions options, RunState state, CancellationToken ct)
    {
        var stopAt = claim.Item.DeadlineAt - options.SpecialistWaitReserve;
        while (true)
        {
            var call = Live(await core.ReadNodeAsync(claim.WorkToken, ct), state);
            if (Refusal(call) is { } refusal) return refusal;
            var result = call.Value!;
            if (result.Status != "Pending" || DateTimeOffset.UtcNow + options.SpecialistPollInterval >= stopAt)
                return JsonSerializer.Serialize(result);
            await Task.Delay(options.SpecialistPollInterval, ct);
        }
    }

    private static async Task<string> IsolatedDiagnosisAsync(ClaimWorkResponse claim, CoreClient core, AgentsHostOptions options, RunState state, CancellationToken ct)
    {
        var stopAt = claim.Item.DeadlineAt - options.SpecialistWaitReserve;
        while (DateTimeOffset.UtcNow < stopAt)
        {
            var call = Live(await core.RequestIsolatedDiagnosisAsync(claim.WorkToken, ct), state);
            if (call.Outcome != ToolOutcome.Ok || call.Value is null) return "Refused";
            var status = call.Value.Status;
            if (status is "Succeeded" or "Failed" or "Refused" or "Cancelled" or "Unknown") return status;
            if (status is not ("Queued" or "Claimed" or "Starting" or "Running")) return "Refused";
            await Task.Delay(options.SpecialistPollInterval, ct);
        }
        return "Unknown";
    }
    private static async Task<string> RepositoryPreparationAsync(ClaimWorkResponse claim, CoreClient core, AgentsHostOptions options, RunState state, CancellationToken ct)
    {
        var stopAt = claim.Item.DeadlineAt - options.SpecialistWaitReserve;
        while (DateTimeOffset.UtcNow < stopAt)
        {
            var call = Live(await core.RequestRepositoryPreparationAsync(claim.WorkToken, ct), state);
            if (call.Outcome != ToolOutcome.Ok || call.Value is null) return "Refused";
            var status = call.Value.Status;
            if (status is "Succeeded" or "Failed" or "Refused" or "Cancelled" or "Unknown") return status;
            if (status is not ("Queued" or "Claimed" or "Starting" or "Running")) return "Refused";
            await Task.Delay(options.SpecialistPollInterval, ct);
        }
        return "Unknown";
    }

    private static async Task<string> RepositoryApplicationAsync(ClaimWorkResponse claim, CoreClient core, AgentsHostOptions options, RunState state, CancellationToken ct)
    {
        var stopAt = claim.Item.DeadlineAt - options.SpecialistWaitReserve;
        while (DateTimeOffset.UtcNow < stopAt)
        {
            var call = Live(await core.RequestRepositoryApplicationAsync(claim.WorkToken, ct), state);
            if (call.Outcome != ToolOutcome.Ok || call.Value is null) return "Refused";
            var status = call.Value.Status;
            if (status is "Succeeded" or "Failed" or "Refused" or "Cancelled" or "Unknown") return status;
            if (status is not ("Queued" or "Claimed" or "Starting" or "Running")) return "Refused";
            await Task.Delay(options.SpecialistPollInterval, ct);
        }
        return "Unknown";
    }
}
