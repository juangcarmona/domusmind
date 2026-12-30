using System.Security.Cryptography;
using System.Text.RegularExpressions;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Operation;

/// <summary>
/// Acting on devices (BR-HOME-ACCESS, FR-HOME-ACTIONS). An action is persisted when it is shown, only the member who asked
/// confirms it, only in the conversation where it was shown, and the confirmation takes a single use of the record before
/// anything is sent. A crash or a lost reply therefore leaves the record claimed or unknown, never sendable again.
/// </summary>
internal sealed partial class HomeActions(
    Func<OperationDbContext> contextFactory,
    IHomeReadingAdapter reading,
    IHomeActionAdapter sending,
    IHomeMembers members,
    TimeProvider time,
    IOptions<HomeActionOptions> options,
    IHouseholdProposalAdmission admission) : IHomeActions
{
    [GeneratedRegex("^[0-9a-f]{16}$")]
    private static partial Regex CodeFormat();

    public static string ExpectedState(HomeActionVerb verb) => verb switch
    {
        HomeActionVerb.TurnOn => "on",
        HomeActionVerb.TurnOff => "off",
        HomeActionVerb.Open => "open",
        HomeActionVerb.Close => "closed",
        HomeActionVerb.Lock => "locked",
        _ => "unlocked",
    };

    private static string Phrase(HomeActionVerb verb) => verb switch
    {
        HomeActionVerb.TurnOn => "Turn on",
        HomeActionVerb.TurnOff => "Turn off",
        HomeActionVerb.Open => "Open",
        HomeActionVerb.Close => "Close",
        HomeActionVerb.Lock => "Lock",
        _ => "Unlock",
    };

    public async Task<HomeOfferAnswer> OfferAsync(HomeAsker asker, HomeActionRequest request, CancellationToken cancellationToken)
    {
        if ((request.EntityId is null && (string.IsNullOrWhiteSpace(request.Room) || string.IsNullOrWhiteSpace(request.Kind)))
            || !Enum.IsDefined(request.Verb)
            || asker.Channel == HomeChannel.Telegram && asker.ConversationId is null)
            return new(HomeOfferStatus.NotAvailable);
        var member = await members.FindLinkedAsync(asker.FamilyId, asker.UserId, cancellationToken);
        if (member is null || !await admission.IsOpenAsync(asker.FamilyId, cancellationToken))
            return new(HomeOfferStatus.NotAvailable);

        await using var db = contextFactory();
        var connections = await db.HomeAssistantConnections.AsNoTracking().Include(x => x.Entities).Include(x => x.Operations)
            .Where(x => x.AssignedFamilyId == asker.FamilyId && x.OpenedToFamily && x.OpenedFamilyId == asker.FamilyId).ToListAsync(cancellationToken);
        var matches = connections
            .Where(c => request.Home is null || string.Equals(c.Name, request.Home, StringComparison.OrdinalIgnoreCase))
            .Where(c => c.CanUse("read-state", reading.RequiredDefinition))
            .SelectMany(c => c.Entities
                .Where(e => e.Present && e.Classified && !e.Restricted
                    && PersistedHomeReadingService.Matches(e, request.Room, request.Kind, request.EntityId))
                .Where(e => sending.OperationFor(e.EntityId, request.Verb) is { } operation
                    && c.CanUse(operation.Key, operation.Definition))
                .Select(e => (Connection: c, Entity: e))).ToArray();
        if (matches.Length > 1) return new(HomeOfferStatus.Ambiguous);
        if (matches.Length == 0) return new(HomeOfferStatus.NotAvailable);

        var (connection, entity) = matches[0];
        if (entity.IsSecurity)
        {
            if (asker.Channel == HomeChannel.Telegram) return new(HomeOfferStatus.SecurityOnlyInWebChats);
            if (!member.IsAdult) return new(HomeOfferStatus.SecurityOnlyForAdults);
        }

        if (!await admission.IsOpenAsync(asker.FamilyId, cancellationToken)) return new(HomeOfferStatus.NotAvailable);
        var now = time.GetUtcNow();
        var description = $"{Phrase(request.Verb)} {entity.Room} {entity.Kind} in {connection.Name} ({entity.EntityId})";
        var record = new HomeActionRecord(Guid.NewGuid(), NewCode(), asker.FamilyId, asker.UserId, member.MemberId, asker.Channel.ToString(),
            asker.ConversationId, connection.Id, entity.EntityId, request.Verb.ToString(), description, now, now + options.Value.OfferLifetime);
        db.HomeActionRecords.Add(record);
        await db.SaveChangesAsync(cancellationToken);
        return new(HomeOfferStatus.Offered, new HomeActionOffer(record.Code, description, record.ExpiresAt));
    }

    public async Task<HomeConfirmAnswer> CancelAsync(HomeAsker asker, string code, CancellationToken cancellationToken)
    {
        await using var db = contextFactory();
        var record = await FindAsync(db, asker, code, cancellationToken);
        if (record is null) return new(HomeConfirmStatus.NoSuchOffer);
        if (record.State != HomeActionRecord.Offered) return Used(record);
        record.Cancel(time.GetUtcNow());
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return new(HomeConfirmStatus.AlreadyUsed); }
        return new(HomeConfirmStatus.Cancelled, record.Description);
    }

    public async Task<IReadOnlyList<HomeActionOffer>> PendingAsync(HomeAsker asker, CancellationToken cancellationToken)
    {
        await using var db = contextFactory();
        var now = time.GetUtcNow();
        var channel = asker.Channel.ToString();
        var rows = await db.HomeActionRecords.AsNoTracking()
            .Where(x => x.FamilyId == asker.FamilyId && x.UserId == asker.UserId && x.Channel == channel && x.ConversationId == asker.ConversationId
                && x.State == HomeActionRecord.Offered && x.ExpiresAt > now).ToListAsync(cancellationToken);
        return [.. rows.OrderBy(x => x.CreatedAt).Select(x => new HomeActionOffer(x.Code, x.Description, x.ExpiresAt))];
    }

    public async Task<bool> IsDisclosureCurrentAsync(HomeAsker asker, string code, CancellationToken ct)
    {
        await using var db = contextFactory();
        var record = await FindAsync(db, asker, code, ct);
        if (record is null) return false;
        return record.Batch is null ? await StillAllowedAsync(asker, record, ct)
            : await BatchConnectionAsync(asker, record, ReadBatch(record), ct) is not null;
    }

    public Task<HomeConfirmAnswer> ConfirmAsync(HomeAsker asker, string code, CancellationToken cancellationToken) =>
        ConfirmWithAuthorityAsync(asker, code, _ => Task.FromResult(true), cancellationToken);

    public async Task<HomeConfirmAnswer> ConfirmWithAuthorityAsync(HomeAsker asker, string code,
        Func<CancellationToken, Task<bool>> current, CancellationToken cancellationToken)
    {
        await using var db = contextFactory();
        var record = await FindAsync(db, asker, code, cancellationToken);
        if (record is null) return new(HomeConfirmStatus.NoSuchOffer);
        if (record.State != HomeActionRecord.Offered) return Used(record);
        if (record.ExpiresAt <= time.GetUtcNow()) return new(HomeConfirmStatus.NoSuchOffer);
        if (record.Batch is not null)
            return await ConfirmBatchAsync(db, asker, record, current, cancellationToken);
        var verb = Enum.Parse<HomeActionVerb>(record.Verb);

        // Authority is decided again now, not when the action was shown. A change in between stops the action for good.
        if (!await StillAllowedAsync(asker, record, cancellationToken))
            return await RefuseAsync(db, record, cancellationToken);

        // The home must answer before the offer is spent: an unreachable home leaves the offer to confirm again later.
        HomeObservation? before;
        try { before = await reading.ReadAsync(record.ConnectionId, record.EntityId, cancellationToken); }
        catch (HttpRequestException) { return new(HomeConfirmStatus.NotSent, record.Description); }
        catch (TimeoutException) { return new(HomeConfirmStatus.NotSent, record.Description); }
        if (before is null || before.Source != record.EntityId || before.ObservedAt > time.GetUtcNow())
            return new(HomeConfirmStatus.NotSent, record.Description);

        var claimedAt = time.GetUtcNow();
        if (record.ExpiresAt <= claimedAt)
            return new(HomeConfirmStatus.NoSuchOffer);
        record.Claim(claimedAt);
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return new(HomeConfirmStatus.AlreadyUsed, record.Description); }
        var expected = ExpectedState(verb);

        // Authority again after the claim: a revocation that landed while this confirmation was running still wins.
        if (!await StillAllowedAsync(asker, record, CancellationToken.None) || !await current(CancellationToken.None))
            return await Finish(db, record, HomeActionRecord.NotSent, null, HomeConfirmStatus.NotSent);

        var sentAt = time.GetUtcNow();
        if (record.ExpiresAt <= sentAt)
            return await Finish(db, record, HomeActionRecord.NotSent, null, HomeConfirmStatus.NotSent);
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(options.Value.SendTimeout);
            if (await sending.SendAsync(record.ConnectionId, record.EntityId, verb, timeout.Token) == HomeSendResult.Rejected)
                return await Finish(db, record, HomeActionRecord.NotSent, null, HomeConfirmStatus.NotSent);
        }
        catch (Exception)
        {
            // The command may have reached the home. It is never sent again; the result is unknown.
            return await Finish(db, record, HomeActionRecord.Unknown, null, HomeConfirmStatus.ResultUnknown);
        }

        var alreadyExpected = Same(before.Value, expected);
        HomeObservation? last = null;
        for (var attempt = 0; attempt < Math.Max(1, options.Value.ReportAttempts); attempt++)
        {
            if (attempt > 0 && options.Value.ReportInterval > TimeSpan.Zero)
                await Task.Delay(options.Value.ReportInterval, time, CancellationToken.None);
            if (!await StillAllowedAsync(asker, record, CancellationToken.None))
                return await Finish(db, record, HomeActionRecord.Unknown, null, HomeConfirmStatus.ResultUnknown);
            HomeObservation? report;
            try { report = await reading.ReadAsync(record.ConnectionId, record.EntityId, CancellationToken.None); }
            catch (Exception) { continue; }

            if (report is null || report.Source != record.EntityId || report.ObservedAt > time.GetUtcNow())
                continue;
            if (!await StillAllowedAsync(asker, record, CancellationToken.None))
                return await Finish(db, record, HomeActionRecord.Unknown, null, HomeConfirmStatus.ResultUnknown);
            last = report;
            // A report counts when the device says it is in the expected state after the command was sent.
            if (Same(report.Value, expected) && (report.ObservedAt >= sentAt || alreadyExpected))
                return await Finish(db, record, HomeActionRecord.Done, report, HomeConfirmStatus.Done);
        }

        if (last is not null && !await StillAllowedAsync(asker, record, CancellationToken.None))
            last = null;
        return await Finish(db, record, HomeActionRecord.Unknown, last, HomeConfirmStatus.ResultUnknown);
    }

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private static HomeConfirmAnswer Used(HomeActionRecord record) =>
        record.State == HomeActionRecord.Cancelled ? new(HomeConfirmStatus.NoSuchOffer) : new(HomeConfirmStatus.AlreadyUsed, record.Description);

    private async Task<HomeConfirmAnswer> RefuseAsync(OperationDbContext db, HomeActionRecord record, CancellationToken cancellationToken)
    {
        record.Refuse(time.GetUtcNow());
        try { await db.SaveChangesAsync(cancellationToken); } catch (DbUpdateConcurrencyException) { return new(HomeConfirmStatus.AlreadyUsed); }
        return new(HomeConfirmStatus.NotSent, record.Description);
    }

    private async Task<HomeConfirmAnswer> Finish(OperationDbContext db, HomeActionRecord record, string state, HomeObservation? report, HomeConfirmStatus status)
    {
        // Persist whatever happens, even when the caller is gone: the record is the proof that the action was or was not sent.
        record.Complete(state, time.GetUtcNow(), report?.Value, report?.ObservedAt);
        await db.SaveChangesAsync(CancellationToken.None);
        return new(status, record.Description, report is null ? null : new HomeReportedState(report.Value, report.ObservedAt));
    }

    private async Task<HomeActionRecord?> FindAsync(OperationDbContext db, HomeAsker asker, string code, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(code) || !CodeFormat().IsMatch(code)) return null;
        var record = await db.HomeActionRecords.SingleOrDefaultAsync(x => x.Code == code, cancellationToken);
        return record is not null && record.UserId == asker.UserId && record.FamilyId == asker.FamilyId
            && record.Channel == asker.Channel.ToString() && record.ConversationId == asker.ConversationId ? record : null;
    }

    private async Task<bool> StillAllowedAsync(HomeAsker asker, HomeActionRecord record, CancellationToken cancellationToken)
    {
        var member = await members.FindLinkedAsync(asker.FamilyId, asker.UserId, cancellationToken);
        if (member is null) return false;
        await using var db = contextFactory();
        var connection = await db.HomeAssistantConnections.AsNoTracking().Include(x => x.Entities).Include(x => x.Operations)
            .SingleOrDefaultAsync(x => x.Id == record.ConnectionId, cancellationToken);
        if (connection is null || connection.AssignedFamilyId != asker.FamilyId || !connection.OpenedToFamily || connection.OpenedFamilyId != asker.FamilyId
            || !connection.CanUse("read-state", reading.RequiredDefinition)
            || sending.OperationFor(record.EntityId, Enum.Parse<HomeActionVerb>(record.Verb)) is not { } operation
            || !connection.CanUse(operation.Key, operation.Definition)) return false;
        var entity = connection.Entities.SingleOrDefault(x => x.EntityId == record.EntityId);
        if (entity is null || !entity.Present || !entity.Classified || entity.Restricted) return false;
        return (!entity.IsSecurity || asker.Channel == HomeChannel.WebChats && member.IsAdult)
            && await admission.IsOpenAsync(record.FamilyId, cancellationToken);
    }

    private static string NewCode() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8));
}
