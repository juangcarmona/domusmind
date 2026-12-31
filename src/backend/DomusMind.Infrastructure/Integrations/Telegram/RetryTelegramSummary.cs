using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Family.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

/// <summary>Sends once more a daily summary that did not run, until the end of the day on which it had to be sent (BR-TELEGRAM-JOB-POLICY).</summary>
internal static class RetryTelegramSummary
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/families/{familyId:guid}/telegram/shared-agenda/retry", async (Guid familyId, RetryTelegramSummaryRequest request,
            ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (user.UserId is not { } actor) return Results.Unauthorized();
            try { return Results.Ok(await commands.Dispatch(new Command(familyId, actor, request.ExpectedJobRevision), ct)); }
            catch (UnauthorizedAccessException) { return Results.Forbid(); }
            catch (TelegramOperationException error) { return Results.Conflict(new { code = error.Code }); }
        })
        .Produces<TelegramMutationResult>().Produces(StatusCodes.Status401Unauthorized).Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status409Conflict).RequireAuthorization().WithTags("Telegram");

    /// <summary>True when the last occurrence is certain not to have been sent, was never retried, and its day has not ended.</summary>
    internal static bool IsPossible(TelegramPublicationJobRecord job, TelegramExecutionRecord? last, QuietHours quiet, DateTime now)
    {
        if (job.State != "Enabled" || last is not { DueAtUtc: not null, ScheduledLocalDate: { } date } || last.JobRevision != job.Revision
            || job.RetryDate == date || !DidNotRun(last) || !TelegramPublicationTiming.TryZone(job.TimeZoneId, out var zone)) return false;
        var local = LocalTime.At(now, zone!);
        return DateOnly.FromDateTime(local) == DateOnly.FromDateTime(LocalTime.At(last.SourceSentAtUtc, zone!))
            && !quiet.Contains(TimeOnly.FromDateTime(local));
    }

    /// <summary>No part of it was sent, or may have been sent, and nobody asked for it to stop.</summary>
    internal static bool DidNotRun(TelegramExecutionRecord last) => last.State is "Skipped" or "Failed" or "Cancelled"
        && last.Reason is not ("partial_policy" or "partial_failed" or "job_configuration_changed");

    internal sealed record Command(Guid FamilyId, Guid UserId, long ExpectedJobRevision) : ICommand<TelegramMutationResult>;

    internal sealed class Handler(DomusMindDbContext db, TelegramAccess access, TelegramSharedAgenda agenda, TimeProvider clock)
        : ICommandHandler<Command, TelegramMutationResult>
    {
        public async Task<TelegramMutationResult> Handle(Command command, CancellationToken cancellationToken)
        {
            await access.RequireManagerAsync(command.FamilyId, command.UserId, cancellationToken);
            var pairing = await agenda.PairingAsync(command.FamilyId, cancellationToken) ?? throw new TelegramOperationException("not_paired");
            var quiet = await agenda.QuietHoursAsync(command.FamilyId, cancellationToken);
            await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
            var job = await db.Set<TelegramPublicationJobRecord>().FromSqlInterpolated(
                $"SELECT * FROM telegram_publication_jobs WHERE pairing_id = {pairing.Id} FOR UPDATE").SingleOrDefaultAsync(cancellationToken);
            if (job?.Revision != command.ExpectedJobRevision) throw new TelegramOperationException("configuration_changed");
            var last = await db.Set<TelegramExecutionRecord>().SingleOrDefaultAsync(row => row.Id == job.LastExecutionId && row.JobId == job.Id, cancellationToken);
            var now = clock.GetUtcNow().UtcDateTime;
            if (!IsPossible(job, last, quiet, now)) throw new TelegramOperationException("summary_retry_unavailable");

            // The occurrence is open again under the same identity. The scheduler makes every check before it runs.
            var date = last!.ScheduledLocalDate!.Value;
            (job.RetryDate, job.RetryRequestedAtUtc, job.LocalDateFence) = (date, now, date.AddDays(-1));
            (job.ActiveExecutionId, job.LastExecutionId) = (null, null);
            await db.Set<TelegramDeliveryPartRecord>().Where(part => part.ExecutionId == last.Id).ExecuteDeleteAsync(cancellationToken);
            db.Set<TelegramExecutionRecord>().Remove(last);
            db.Set<TelegramSecurityAuditRecord>().Add(new()
            {
                Id = Guid.NewGuid(), PairingId = pairing.Id, JobId = job.Id, ActorUserId = command.UserId, Action = "summary_retried", AtUtc = now,
            });
            await db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return new(job.Id, "RetryRequested");
        }
    }
}
