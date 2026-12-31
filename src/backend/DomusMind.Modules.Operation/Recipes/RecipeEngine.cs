using DomusMind.Modules.Chats.Contracts;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DomusMind.Modules.Operation.Recipes;

/// <summary>
/// One pass over the maintenance recipes: reads what the machines answered, starts the runs that are due, tells the operator
/// and removes records after 90 days. A run that nobody could start within an hour is missed and never made up for.
/// </summary>
internal sealed class RecipeEngine(OperationDbContext db, TimeProvider time, IHouseholdReader? households = null, IChatPublications? chats = null)
{
    public static TimeSpan StartWindow { get; } = TimeSpan.FromHours(1);
    public static TimeSpan Retention { get; } = TimeSpan.FromDays(90);

    public async Task TickAsync(CancellationToken cancellationToken)
    {
        await LeaseExpiry.SweepAsync(db, time.GetUtcNow(), cancellationToken);
        await SettleAsync(cancellationToken);
        await ScheduleAsync(cancellationToken);
        await TellAsync(cancellationToken);
        await ForgetAsync(cancellationToken);
    }

    private async Task SettleAsync(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        foreach (var run in await db.RecipeRuns.Where(r => r.CompletedAt == null).ToListAsync(cancellationToken))
        {
            var request = await db.Requests.SingleOrDefaultAsync(r => r.Id == run.RequestId, cancellationToken);
            if (request is { State: RequestState.Queued } && now - request.CreatedAt > StartWindow)
            {
                request.State = RequestState.Cancelled;
                request.Outcome = "machine_unavailable";
                request.CompletedAt = now;
            }

            switch (request?.State)
            {
                case RequestState.Queued or RequestState.Claimed:
                    continue;
                case RequestState.Completed:
                    run.Outcome = request.Outcome;
                    run.Reason = await db.Observations.Where(o => o.RequestId == request.Id).Select(o => o.ReasonCode).SingleOrDefaultAsync(cancellationToken);
                    var items = (await RecipeAuthority.ReportAsync(db, request.Id, cancellationToken))?.Items ?? [];
                    run.Changed = items.Count(i => i.Result is RecipeItemResult.Changed or RecipeItemResult.Change);
                    run.Kept = items.Count(i => i.Result == RecipeItemResult.Kept);
                    run.Failed = items.Count(i => i.Result == RecipeItemResult.Failed);
                    break;
                case RequestState.Expired:
                    (run.Outcome, run.Reason) = (RecipeOutcomes.Unknown, "no_answer");
                    break;
                default:
                    (run.Outcome, run.Reason) = (RecipeOutcomes.Missed, request?.Outcome == "machine_unavailable" ? request.Outcome : "not_allowed");
                    break;
            }

            run.CompletedAt = now;
        }

        await SaveAsync(cancellationToken);
    }

    private async Task ScheduleAsync(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        foreach (var approval in await db.RecipeApprovals
                     .Where(a => a.EndedAt == null && a.StoppedAt == null && a.NextRunAt != null && a.NextRunAt <= now).ToListAsync(cancellationToken))
        {
            var due = approval.NextRunAt!.Value;
            string? missed = now - due > StartWindow ? "core_unavailable" : null;
            if (missed is null)
            {
                try
                {
                    await RecipeAuthority.StartAsync(db, approval, due, now, cancellationToken);
                }
                catch (OperationException refusal)
                {
                    missed = refusal.Code;
                }
            }

            if (missed is not null)
            {
                db.RecipeRuns.Add(new RecipeRun
                {
                    Id = Guid.NewGuid(), ApprovalId = approval.Id, NodeId = approval.NodeId, Folder = approval.Folder, Digest = approval.Digest,
                    Applies = true, DueAt = due, CreatedAt = now, CompletedAt = now, Outcome = RecipeOutcomes.Missed, Reason = missed,
                });
            }

            approval.Schedule(now);
            await SaveAsync(cancellationToken);
        }
    }

    /// <summary>The operator is told when a run changed something, failed or has a doubt. A run with nothing to do stays silent.</summary>
    private async Task TellAsync(CancellationToken cancellationToken)
    {
        var pending = await (from run in db.RecipeRuns
                join approval in db.RecipeApprovals on run.ApprovalId equals approval.Id
                join node in db.Nodes on run.NodeId equals node.Id
                where run.Applies && run.CompletedAt != null && run.NotifiedAt == null
                orderby run.CompletedAt
                select new { run, approval, node.Name }).Take(32).ToListAsync(cancellationToken);
        foreach (var item in pending)
        {
            if (item.run is not { Outcome: RecipeOutcomes.Succeeded, Changed: 0 })
            {
                if (chats is null || item.approval.FamilyId is not { } family) continue;
                var language = households is null ? null : (await households.GetSettingsAsync(family, cancellationToken))?.PrimaryLanguageCode;
                var outcome = await chats.PublishNoticeAsync(new AgentNotice(family, item.approval.ApprovedBy, "DomusMind", $"recipe-run:{item.run.Id:N}",
                    RecipeNotice.Text(item.run, item.approval, item.Name, language)), cancellationToken);
                if (outcome is not (NoticeOutcome.Delivered or NoticeOutcome.RecipientNotFound)) continue;
            }

            item.run.NotifiedAt = time.GetUtcNow();
        }

        await SaveAsync(cancellationToken);
    }

    private async Task ForgetAsync(CancellationToken cancellationToken)
    {
        var limit = time.GetUtcNow() - Retention;
        var old = await db.RecipeRuns.Where(r => r.CompletedAt != null && r.CompletedAt < limit).Take(200).ToListAsync(cancellationToken);
        if (old.Count == 0) return;
        var requests = old.Where(r => r.RequestId != null).Select(r => r.RequestId!.Value).ToList();
        db.Observations.RemoveRange(await db.Observations.Where(o => requests.Contains(o.RequestId)).ToListAsync(cancellationToken));
        db.Requests.RemoveRange(await db.Requests.Where(r => requests.Contains(r.Id)).ToListAsync(cancellationToken));
        db.RecipeRuns.RemoveRange(old);
        await SaveAsync(cancellationToken);
    }

    /// <summary>Another pass, an answer or the operator may change the same row first. Then this pass forgets its work and the next one repeats it.</summary>
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
        }
    }
}

/// <summary>The private notice of one run, without the list, which stays on the page of the operator.</summary>
internal static class RecipeNotice
{
    public static string Text(RecipeRun run, RecipeApproval approval, string node, string? language)
    {
        var spanish = language?.Split('-', '_')[0].Equals("es", StringComparison.OrdinalIgnoreCase) == true;
        var what = $"«{approval.Title}» ({node})";
        if (spanish)
        {
            return what + ": " + run.Outcome switch
            {
                RecipeOutcomes.Succeeded => $"{run.Changed} cambios hechos y {run.Kept} cosas conservadas.",
                RecipeOutcomes.Failed when run.Reason == RecipeProtocol.OverLimit => $"no se ha cambiado nada, porque había {run.Changed} cambios y el límite es {approval.MaximumChanges}.",
                RecipeOutcomes.Failed when run.Failed > 0 => $"{run.Changed} cambios hechos y {run.Failed} que han fallado.",
                RecipeOutcomes.Failed => "ha fallado antes de cambiar nada.",
                RecipeOutcomes.Refused => "la máquina no la ha aceptado y no ha cambiado nada.",
                RecipeOutcomes.Unknown => "no se sabe si ha terminado. No se repetirá sola.",
                _ => "no se ha ejecutado a su hora. No se hará más tarde.",
            } + " Los detalles están en Mantenimiento.";
        }

        return what + ": " + run.Outcome switch
        {
            RecipeOutcomes.Succeeded => $"{run.Changed} changes made and {run.Kept} things kept.",
            RecipeOutcomes.Failed when run.Reason == RecipeProtocol.OverLimit => $"nothing changed, because there were {run.Changed} changes and the limit is {approval.MaximumChanges}.",
            RecipeOutcomes.Failed when run.Failed > 0 => $"{run.Changed} changes made and {run.Failed} that failed.",
            RecipeOutcomes.Failed => "it failed before it changed anything.",
            RecipeOutcomes.Refused => "the machine did not accept it and nothing changed.",
            RecipeOutcomes.Unknown => "it is not known whether it finished. It will not repeat by itself.",
            _ => "it did not run at its time. It will not run later.",
        } + " The details are in Maintenance.";
    }
}

internal sealed class RecipeScheduler(IServiceScopeFactory scopes, TimeProvider clock, ILogger<RecipeScheduler> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, clock);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    using var scope = scopes.CreateScope();
                    await scope.ServiceProvider.GetRequiredService<RecipeEngine>().TickAsync(stoppingToken);
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    logger.LogWarning(exception, "The maintenance pass failed; it will run again.");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}
