using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramAnswerExecution(DomusMindDbContext db, TelegramStreamStore streams,
    TelegramProcessIdentity process, TelegramReadAuthority authority, TelegramInvocationAdmission admission,
    TelegramAnswerProducer producer, TelegramPublicationPolicy publications, TelegramDailyAgendaProducer daily, ITelegramTransientBodies bodies, TelegramExecutionFinalizer finalizer, TimeProvider clock,
    TelegramGroupDocumentAnswers? documents = null, ILogger<TelegramAnswerExecution>? logger = null,
    ITelegramShoppingActions? shopping = null, TelegramHelp? help = null, TelegramOwlReceipts? owlReceipts = null)
{
    public async Task<bool> ProduceAsync(Guid id, CancellationToken ct)
    {
        var row = await db.Set<TelegramExecutionRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id
            && x.ProcessOwnerId == process.Id && x.State == "Accepted", ct);
        if (row is null) return false;
        var now = clock.GetUtcNow().UtcDateTime;
        if (row.BodyExpiresAtUtc <= now || row.SourceSentAtUtc.AddMinutes(30) < now)
        { await finalizer.CloseAsync(id, "Skipped", "invocation_expired", ct); return false; }
        var input = bodies.Read(id, "input", row.InputCiphertext, row.BodyExpiresAtUtc);
        if (input is null && row.JobId is null) { await finalizer.CloseAsync(id, "Failed", "payload_unavailable", ct); return false; }
        var claim = Guid.NewGuid();
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            var stream = await streams.LockAsync(row.BotId, ct);
            if (!streams.Owns(stream, process.Id, row.StreamEpoch)) return false;
            var count = await db.Set<TelegramExecutionRecord>().Where(x => x.Id == id && x.State == "Accepted"
                && x.ProcessOwnerId == process.Id && x.Revision == row.Revision)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "Producing").SetProperty(x => x.ClaimId, claim)
                    .SetProperty(x => x.ClaimExpiresAtUtc, now.AddMinutes(2)).SetProperty(x => x.Revision, x => x.Revision + 1), ct);
            if (count != 1) return false;
            await tx.CommitAsync(ct);
        }
        using var production = CancellationTokenSource.CreateLinkedTokenSource(ct);
        production.CancelAfter(TimeSpan.FromSeconds(60));
        try
        {
            var answer = row switch
            {
                _ when TelegramHelp.IsExecution(row) => help is null ? null : await help.ProduceAsync(row, input!, production.Token),
                { IsShoppingAction: true } when shopping is not null => await shopping.ProduceAsync(row, input!, production.Token),
                { IsShoppingAction: true } => null,
                { IsDocumentSearch: true } => await ProduceDocumentAnswerAsync(row, input!, production.Token),
                _ => await ProduceAgendaOrReadAnswerAsync(row, input, production.Token),
            };
            if (answer is null)
            { await finalizer.CloseAsync(id, "Cancelled", "authorization_revoked", ct); return false; }
            if (!await CommitAsync(row, claim, answer, ct))
            { await finalizer.CloseAsync(id, "Cancelled", "authority_or_claim_changed", ct); return false; }
            if (answer.Specialist is { } provenance)
                logger?.LogInformation("Telegram specialist result persisted from {EvidenceSource}, model {SpecialistModel}, execution {SpecialistExecutionId}",
                    provenance.Source, provenance.Model, provenance.ExecutionId);
            bodies.Forget(id, "input");
            return true;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception)
        { await finalizer.CloseAsync(id, "Failed", "production_failed", ct); return false; }
    }

    private async Task<TelegramProducedAnswer?> ProduceDocumentAnswerAsync(TelegramExecutionRecord row,
        string input, CancellationToken ct)
    {
        if (documents is null || !await admission.IsCurrentAsync(row, ct)) return null;
        var answer = await documents.ProduceAsync(row, input, ct);
        return answer is not null && await documents.IsCurrentAsync(row, answer.DocumentEvidence, ct,
            composed: answer.Producer == TelegramGroupDocumentAnswers.ComposedProducer) ? answer : null;
    }

    private async Task<TelegramProducedAnswer?> ProduceAgendaOrReadAnswerAsync(TelegramExecutionRecord row,
        string? input, CancellationToken ct)
    {
        var job = row.JobId is null ? null : await db.Set<TelegramPublicationJobRecord>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == row.JobId, ct);
        var access = await AuthorizeAsync(row, job, ct);
        if (access is null || !await admission.IsCurrentAsync(row, ct)) return null;
        var answer = job is null
            // The day is the one when the member asked, even if the answer is produced after midnight.
            ? await producer.ProduceAsync(access, input!, TelegramQuestion.Parse(input!, access.Scope.TimeZone,
                new DateTimeOffset(DateTime.SpecifyKind(row.SourceSentAtUtc, DateTimeKind.Utc))), ct)
            : await daily.ProduceAsync(job, row, access, ct);
        access = await AuthorizeAsync(row, job, ct);
        return access is not null && await admission.IsCurrentAsync(row, ct) ? answer : null;
    }

    private Task<AuthorizedTelegramRead?> AuthorizeAsync(TelegramExecutionRecord row, TelegramPublicationJobRecord? job, CancellationToken ct) =>
        row.JobId is null ? authority.AuthorizeAsync(row.GrantId, row.BindingId, ct)
            : job is null ? Task.FromResult<AuthorizedTelegramRead?>(null) : publications.AuthorizeAsync(job, ct);

    private async Task<bool> CommitAsync(TelegramExecutionRecord expected, Guid claim, TelegramProducedAnswer answer, CancellationToken ct)
    {
        if (answer.Parts.Count is < 1 or > 4 || answer.Parts.Any(x => string.IsNullOrEmpty(x) || x.Length > 3500)) return false;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var stream = await streams.LockAsync(expected.BotId, ct);
        if (!streams.Owns(stream, process.Id, expected.StreamEpoch)) return false;
        var now = clock.GetUtcNow().UtcDateTime;
        var row = await db.Set<TelegramExecutionRecord>().SingleOrDefaultAsync(x => x.Id == expected.Id && x.State == "Producing"
            && x.ProcessOwnerId == process.Id && x.ClaimId == claim && x.ClaimExpiresAtUtc > now && x.BodyExpiresAtUtc > now, ct);
        if (row is null || row.SourceSentAtUtc.AddMinutes(30) < now || !await admission.IsCurrentAsync(row, ct)) return false;
        if (answer.Specialist is { } provenance)
        {
            if (answer.Producer != TelegramHerdSpecialist.Producer
                || !Guid.TryParseExact(provenance.ExecutionId, "N", out var remoteId) || remoteId == Guid.Empty)
                return false;
            row.SpecialistSource = provenance.Source;
            row.SpecialistExecutionId = remoteId;
            row.SpecialistModel = provenance.Model;
        }
        row.IsFamilyTimePrompt = row.IsFamilyAction && answer.IsFamilyTimePrompt;
        if (answer.Owl is { } receipt) owlReceipts?.Record(row.Id, receipt);
        row.ResultCiphertext = bodies.Protect(row.Id, "result", JsonSerializer.Serialize(answer with { Buttons = null, Owl = null }), row.BodyExpiresAtUtc);
        row.InputCiphertext = null; row.State = "Produced"; row.ClaimId = null; row.ClaimExpiresAtUtc = null; row.Revision++;
        for (var index = 0; index < answer.Parts.Count; index++)
            db.Set<TelegramDeliveryPartRecord>().Add(new()
            {
                ExecutionId = row.Id, Index = index,
                KeyboardCiphertext = index == 0 && answer.Buttons is not null
                    ? bodies.Protect(row.Id, "keyboard", JsonSerializer.Serialize(answer.Buttons), row.BodyExpiresAtUtc) : null,
                KeyboardExpiresAtUtc = index == 0 && answer.Buttons is not null ? answer.OfferExpiresAtUtc : null,
            });
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return true;
    }
}
