using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class CreateTelegramPublicationHandler(IDomusMindDbContext db, TelegramPublicationConfiguration config)
    : ICommandHandler<CreateTelegramPublicationCommand, TelegramMutationResult>
{
    public async Task<TelegramMutationResult> Handle(CreateTelegramPublicationCommand c, CancellationToken ct)
    {
        var job = await config.FromRequestAsync(c.FamilyId, c.UserId, c.Request, ct);
        db.Set<TelegramPublicationJobRecord>().Add(job); await config.SaveAsync(job, c.UserId, "job_created", ct);
        return new(job.Id, job.State);
    }
}
public sealed class UpdateTelegramPublicationHandler(TelegramPublicationConfiguration config)
    : ICommandHandler<UpdateTelegramPublicationCommand, TelegramMutationResult>
{
    public async Task<TelegramMutationResult> Handle(UpdateTelegramPublicationCommand c, CancellationToken ct)
    {
        var job = await config.LoadAsync(c.FamilyId, c.UserId, c.JobId, c.Request.ExpectedRevision, ct);
        var next = await config.FromRequestAsync(c.FamilyId, c.UserId, c.Request, ct);
        if (job.Name == next.Name && job.GrantId == next.GrantId && job.ResourceIdsJson == next.ResourceIdsJson
            && job.TimeZoneId == next.TimeZoneId && job.AtLocal == next.AtLocal && job.QuietStart == next.QuietStart && job.QuietEnd == next.QuietEnd)
            return new(job.Id, job.State);
        job.Name = next.Name; job.GrantId = next.GrantId; job.PairingId = next.PairingId;
        job.ResourceIdsJson = next.ResourceIdsJson; job.TimeZoneId = next.TimeZoneId; job.AtLocal = next.AtLocal;
        job.QuietStart = next.QuietStart; job.QuietEnd = next.QuietEnd;
        job.State = "Disabled"; job.Reason = "configuration_changed"; job.Revision++; job.EnabledRevision = null;
        job.EnabledAtUtc = null; job.AuthorizedByUserId = null;
        await config.SaveAsync(job, c.UserId, "job_edited", ct); return new(job.Id, job.State, job.Reason);
    }
}
public sealed class EnableTelegramPublicationHandler(TelegramPublicationConfiguration config,
    TelegramReadAuthority reads, TimeProvider clock) : ICommandHandler<EnableTelegramPublicationCommand, TelegramMutationResult>
{
    public async Task<TelegramMutationResult> Handle(EnableTelegramPublicationCommand c, CancellationToken ct)
    {
        var job = await config.LoadAsync(c.FamilyId, c.UserId, c.JobId, c.Request.ExpectedRevision, ct);
        if (job.State == "Enabled") throw new TelegramOperationException("publication_already_enabled");
        var read = await reads.AuthorizeAsync(job.GrantId, null, ct);
        if (!c.Request.AcknowledgeExternalProcessing || read is null || read.Pairing.Id != job.PairingId
            || read.Grant.DisclosedRouteRevision != c.Request.DisclosureRevision
            || TelegramPublicationPolicy.Scope(job, read.Scope) is not { } scope)
            throw new TelegramOperationException("disclosures_or_authority_changed");
        var now = clock.GetUtcNow().UtcDateTime;
        var yesterday = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, scope.TimeZone)).AddDays(-1);
        if (job.LocalDateFence is null || job.LocalDateFence < yesterday) job.LocalDateFence = yesterday;
        job.State = "Enabled"; job.Reason = null; job.Revision++; job.EnabledRevision = job.Revision;
        job.AuthorizedByUserId = c.UserId; job.EnabledAtUtc = now; job.LastScanAtUtc = now;
        job.PairingGeneration = read.Pairing.Generation; job.GrantRevision = read.Grant.Revision;
        job.DisclosedRouteRevision = read.Grant.DisclosedRouteRevision;
        await config.SaveAsync(job, c.UserId, "job_enabled", ct); return new(job.Id, job.State);
    }
}
public sealed class PauseTelegramPublicationHandler(TelegramPublicationConfiguration config)
    : ICommandHandler<PauseTelegramPublicationCommand, TelegramMutationResult>
{
    public async Task<TelegramMutationResult> Handle(PauseTelegramPublicationCommand c, CancellationToken ct)
    {
        var job = await config.LoadAsync(c.FamilyId, c.UserId, c.JobId, c.ExpectedRevision, ct);
        job.State = "Paused"; job.Reason = "manager_paused"; job.Revision++; job.EnabledRevision = null;
        await config.SaveAsync(job, c.UserId, "job_paused", ct); return new(job.Id, job.State, job.Reason);
    }
}
public sealed class RevokeTelegramPublicationHandler(TelegramPublicationConfiguration config, TimeProvider clock)
    : ICommandHandler<RevokeTelegramPublicationCommand, TelegramMutationResult>
{
    public async Task<TelegramMutationResult> Handle(RevokeTelegramPublicationCommand c, CancellationToken ct)
    {
        var job = await config.LoadAsync(c.FamilyId, c.UserId, c.JobId, c.ExpectedRevision, ct);
        job.State = "Revoked"; job.Reason = "manager_revoked"; job.Revision++; job.EnabledRevision = null;
        job.RevokedAtUtc = clock.GetUtcNow().UtcDateTime;
        await config.SaveAsync(job, c.UserId, "job_revoked", ct); return new(job.Id, job.State, job.Reason);
    }
}
