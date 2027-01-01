using DomusMind.Agents.Contracts;
using DomusMind.Agents.Host.Core;
using DomusMind.Agents.Host.Persistence;
using DomusMind.Agents.Host.Running;
using DomusMind.Agents.Host.Skills;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Agents.Host;

/// <summary>
/// The claim loop (ADR-0018, ADR-0022): long-poll the core for one item, keep its lease alive with a heartbeat task while
/// the agent runs, then complete or fail it. A heartbeat the core refuses cancels the run and nothing is reported,
/// because the claim is no longer ours. The loop logs identifiers and codes only, never request or answer text.
/// </summary>
internal sealed class AgentsWorker(
    IServiceScopeFactory scopes,
    CoreClient core,
    AgentRunner runner,
    SkillWorkRunner skillWork,
    SkillSeeder seeder,
    IOptions<AgentsHostOptions> options,
    ILogger<AgentsWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await MigrateAsync(stoppingToken);
        // Owl waits for its parts while it runs, so a part needs a loop other than the one Owl holds (ADR-0022 decision 4).
        var loops = Math.Max(1, options.Value.Concurrency);
        await Task.WhenAll(Enumerable.Range(0, loops).Select(_ => ClaimLoopAsync(stoppingToken)));
    }

    private async Task ClaimLoopAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var claim = await core.ClaimAsync(await core.GetClientTokenAsync(stoppingToken), stoppingToken);
                if (claim is not null) await HandleAsync(claim, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // Any failure of one claim (an unreachable core or database, a malformed body) is logged and retried; it must never end the host.
                logger.LogWarning("The claim loop failed on one pass ({ErrorType}); retrying.", ex.GetType().Name);
                await Task.Delay(options.Value.RetryDelay, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
    }

    private async Task MigrateAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<AgentsDbContext>().Database.MigrateAsync(cancellationToken);
                await seeder.SeedAsync(cancellationToken);
                return;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning("The agents database is not ready ({ErrorType}); retrying.", ex.GetType().Name);
                await Task.Delay(options.Value.RetryDelay, cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
    }

    private async Task HandleAsync(ClaimWorkResponse claim, CancellationToken stoppingToken)
    {
        var item = claim.Item;
        logger.LogInformation("Claimed work item {ItemId} generation {Generation} attempt {Attempt} for agent {Agent}.", item.Id, item.Generation, item.Attempt, item.Agent);
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AgentsDbContext>();
        var run = new AgentRun
        {
            ItemId = item.Id, Generation = item.Generation, Agent = item.Agent,
            Model = options.Value.Model, StartedAt = DateTimeOffset.UtcNow,
        };
        db.Runs.Add(run);
        await db.SaveChangesAsync(stoppingToken);

        using var runCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        runCts.CancelAfter(claim.Item.DeadlineAt - DateTimeOffset.UtcNow is { } left && left > TimeSpan.Zero ? left : TimeSpan.FromSeconds(1));
        var leaseLost = false;
        var heartbeat = Task.Run(async () =>
        {
            try
            {
                while (!runCts.Token.IsCancellationRequested)
                {
                    await Task.Delay(options.Value.HeartbeatInterval, runCts.Token);
                    if (await SafeHeartbeatAsync(claim, runCts.Token) == LeaseCall.Lost)
                    {
                        leaseLost = true;
                        await runCts.CancelAsync();
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
        }, CancellationToken.None);

        RunOutcome outcome;
        try
        {
            outcome = SkillWorkKinds.Is(item.Kind)
                ? await skillWork.RunAsync(claim, runCts.Token)
                : await runner.RunAsync(claim, runCts.Token);
        }
        catch (OperationCanceledException) when (runCts.IsCancellationRequested)
        {
            outcome = new RunOutcome.LeaseGone();
        }
        catch (OperationCanceledException)
        {
            // A timeout inside the model call cancels neither token: report it as a visible, retryable failure.
            outcome = new RunOutcome.Failed(AgentOutcomeCodes.ModelUnavailable, Retryable: true);
        }
        finally
        {
            await runCts.CancelAsync();
            await heartbeat;
        }

        try
        {
            if (leaseLost || outcome is RunOutcome.LeaseGone || stoppingToken.IsCancellationRequested)
            {
                run.Status = stoppingToken.IsCancellationRequested && !leaseLost ? RunStatuses.Cancelled : RunStatuses.LeaseLost;
                logger.LogWarning("Work item {ItemId} generation {Generation} ended without a report: {RunStatus}.", item.Id, item.Generation, run.Status);
            }
            else
            {
                run.Status = await ReportAsync(claim, outcome, run, stoppingToken);
            }
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            run.Status = RunStatuses.Failed;
            logger.LogWarning("The core did not accept the report for work item {ItemId} ({ErrorType}).", item.Id, ex.GetType().Name);
            await TryFailAsync(claim);
        }
        finally
        {
            if (run.Status == RunStatuses.Running) run.Status = RunStatuses.Cancelled;
            run.FinishedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(CancellationToken.None);
        }
    }

    /// <summary>Best effort after the core refused a completion: end the item with a code the member can read instead of leaving it to the lease.</summary>
    private async Task TryFailAsync(ClaimWorkResponse claim)
    {
        try
        {
            await core.FailAsync(claim.WorkToken, claim.Item.Id, AgentOutcomeCodes.AgentsUnavailable, retryable: false, CancellationToken.None);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning("Work item {ItemId} could not be failed either ({ErrorType}); its lease will expire.", claim.Item.Id, ex.GetType().Name);
        }
    }

    private async Task<string> ReportAsync(ClaimWorkResponse claim, RunOutcome outcome, AgentRun run, CancellationToken cancellationToken)
    {
        var item = claim.Item;
        switch (outcome)
        {
            case RunOutcome.Completed done:
                run.PromptTokens = done.PromptTokens;
                run.CompletionTokens = done.CompletionTokens;
                var completed = await core.CompleteAsync(claim.WorkToken, item.Id, done.Answer, cancellationToken, done.SkillReview, done.SkillRollback, done.Shopping, done.Plan);
                logger.LogInformation("Completed work item {ItemId}.", item.Id);
                return completed == LeaseCall.Lost ? RunStatuses.LeaseLost : RunStatuses.Completed;
            case RunOutcome.Failed failed:
                var reported = await core.FailAsync(claim.WorkToken, item.Id, failed.Code, failed.Retryable, cancellationToken);
                logger.LogWarning("Failed work item {ItemId} with code {Code}, retryable {Retryable}.", item.Id, failed.Code, failed.Retryable);
                return reported == LeaseCall.Lost ? RunStatuses.LeaseLost : RunStatuses.Failed;
            default:
                return RunStatuses.LeaseLost;
        }
    }

    private async Task<LeaseCall> SafeHeartbeatAsync(ClaimWorkResponse claim, CancellationToken cancellationToken)
    {
        try
        {
            return await core.HeartbeatAsync(claim.WorkToken, claim.Item.Id, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning("A heartbeat for work item {ItemId} did not reach the core ({ErrorType}).", claim.Item.Id, ex.GetType().Name);
            return LeaseCall.Accepted;
        }
    }
}
