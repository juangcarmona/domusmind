using System.Text.Json;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

internal sealed partial class HomeActions
{
    private sealed record Batch(long ConnectionRevision, HomePreparedAction[] Actions);

    public async Task<HomeActionDiscovery> DiscoverAsync(HomeAsker asker, string home, string entityId, CancellationToken ct)
    {
        var scope = await ResolveBatchAsync(asker, home, [entityId], ct);
        if (scope.Status != HomeOfferStatus.Offered || scope.Connection is not { } connection)
            return new(scope.Status, []);
        var actions = await sending.DiscoverAsync(connection.Id, entityId, ct);
        var current = await ResolveBatchAsync(asker, home, [entityId], ct);
        return current is { Status: HomeOfferStatus.Offered, Connection: { } latest } &&
            latest.Id == connection.Id && latest.Revision == connection.Revision && actions.Count > 0
            ? new(HomeOfferStatus.Offered, actions) : new(HomeOfferStatus.NotAvailable, []);
    }

    public async Task<HomeOfferAnswer> OfferBatchAsync(HomeAsker asker, HomeActionBatchRequest request, CancellationToken ct)
    {
        if (request.Actions is not { Count: >= 1 and <= 2 } actions ||
            actions.Any(action => action is null || action.Operation is not { Length: > 0 and <= 100 }))
            return new(HomeOfferStatus.NotAvailable);
        var ids = actions.Select(action => action.EntityId).ToArray();
        if (ids.Distinct(StringComparer.Ordinal).Count() != ids.Length)
            return new(HomeOfferStatus.NotAvailable);

        var scope = await ResolveBatchAsync(asker, request.Home, ids, ct);
        if (scope.Status != HomeOfferStatus.Offered || scope.Connection is not { } connection)
            return new(scope.Status);

        var prepared = new List<HomePreparedAction>();
        var previews = new List<string>();
        foreach (var action in actions)
        {
            var available = await sending.DiscoverAsync(connection.Id, action.EntityId, ct);
            if (available.SingleOrDefault(item => item.Operation == action.Operation) is not { } descriptor ||
                HomeActionArguments.Validate(descriptor, action.Arguments, action.UseMaximumIfLower) is not { } arguments)
                return new(HomeOfferStatus.NotAvailable);

            var entity = connection.Entities.Single(item => item.EntityId == action.EntityId);
            var label = $"{entity.Room} ({entity.EntityId})";
            var values = string.Join(", ", arguments.Select(argument =>
                $"{argument.Key}={DisplayArgument(argument.Value)}{(argument.Key == "temperature" ? descriptor.Unit : null)}"));
            previews.Add($"{label}: {descriptor.Operation}{(values.Length > 0 ? $" ({values})" : "")}");
            prepared.Add(new(action.EntityId, descriptor.Operation, arguments, HomeActionArguments.Definition(descriptor), label));
        }

        var description = $"{connection.Name}\n{string.Join('\n', previews)}";
        if (description.Length > 400) return new(HomeOfferStatus.NotAvailable);
        var current = await ResolveBatchAsync(asker, request.Home, ids, ct);
        if (current.Status != HomeOfferStatus.Offered || current.Connection?.Id != connection.Id ||
            current.Connection.Revision != connection.Revision || current.Member?.MemberId != scope.Member?.MemberId)
            return new(HomeOfferStatus.NotAvailable);

        await using var db = contextFactory();
        var now = time.GetUtcNow();
        var record = new HomeActionRecord(Guid.NewGuid(), NewCode(), asker.FamilyId, asker.UserId, scope.Member!.MemberId,
            asker.Channel.ToString(), asker.ConversationId, connection.Id, prepared[0].EntityId, "DiscoveredBatch",
            description, now, now + options.Value.OfferLifetime,
            JsonSerializer.Serialize(new Batch(connection.Revision, prepared.ToArray())));
        db.HomeActionRecords.Add(record);
        await db.SaveChangesAsync(ct);
        return new(HomeOfferStatus.Offered, new(record.Code, description, record.ExpiresAt));
    }

    private static string DisplayArgument(JsonElement value) =>
        value.ValueKind == JsonValueKind.String ? value.GetString()! : value.GetRawText();

    private async Task<(HomeOfferStatus Status, HomeAssistantConnection? Connection, HomeMember? Member)> ResolveBatchAsync(
        HomeAsker asker, string home, string[] ids, CancellationToken ct)
    {
        if (home is not { Length: > 0 and <= 200 } || ids.Any(id => id is not { Length: > 0 and <= 255 }) ||
            asker.Channel == HomeChannel.Telegram && asker.ConversationId is null ||
            await members.FindLinkedAsync(asker.FamilyId, asker.UserId, ct) is not { } member ||
            !await admission.IsOpenAsync(asker.FamilyId, ct))
            return (HomeOfferStatus.NotAvailable, null, null);

        await using var db = contextFactory();
        var connections = await db.HomeAssistantConnections.AsNoTracking().Include(x => x.Entities).Include(x => x.Operations)
            .Where(x => x.AssignedFamilyId == asker.FamilyId && x.OpenedToFamily && x.OpenedFamilyId == asker.FamilyId).ToListAsync(ct);
        var matches = connections.Where(item => string.Equals(item.Name, home, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (matches.Length != 1 || !matches[0].CanUse("read-state", reading.RequiredDefinition))
            return (HomeOfferStatus.NotAvailable, null, null);

        var connection = matches[0];
        var entities = connection.Entities.Where(item => ids.Contains(item.EntityId, StringComparer.Ordinal) &&
            item.Present && item.Classified && !item.Restricted).ToArray();
        if (entities.Length != ids.Length)
            return (HomeOfferStatus.NotAvailable, null, null);
        if (entities.Any(entity => entity.IsSecurity) && asker.Channel == HomeChannel.Telegram)
            return (HomeOfferStatus.SecurityOnlyInWebChats, null, null);
        if (entities.Any(entity => entity.IsSecurity) && !member.IsAdult)
            return (HomeOfferStatus.SecurityOnlyForAdults, null, null);
        if (connection.OpenedDisclosureRevision != HomeDisclosure.Revision)
            return (HomeOfferStatus.ActionConsentRequired, null, null);
        return (HomeOfferStatus.Offered, connection, member);
    }

    private static Batch ReadBatch(HomeActionRecord record) => JsonSerializer.Deserialize<Batch>(record.Batch!)!;

    private async Task<HomeAssistantConnection?> BatchConnectionAsync(HomeAsker asker, HomeActionRecord record, Batch batch, CancellationToken ct)
    {
        await using var db = contextFactory();
        var name = await db.HomeAssistantConnections.AsNoTracking().Where(item => item.Id == record.ConnectionId &&
            item.Revision == batch.ConnectionRevision && item.AssignedFamilyId == asker.FamilyId)
            .Select(item => item.Name).SingleOrDefaultAsync(ct);
        if (name is null) return null;
        var scope = await ResolveBatchAsync(asker, name, batch.Actions.Select(action => action.EntityId).ToArray(), ct);
        var connection = scope.Connection;
        return scope.Status == HomeOfferStatus.Offered && scope.Member?.MemberId == record.MemberId &&
            connection?.Id == record.ConnectionId && connection.Revision == batch.ConnectionRevision ? connection : null;
    }

    private async Task<HomeConfirmAnswer> ConfirmBatchAsync(OperationDbContext db, HomeAsker asker, HomeActionRecord record,
        Func<CancellationToken, Task<bool>> current, CancellationToken ct)
    {
        var batch = ReadBatch(record);
        if (await BatchConnectionAsync(asker, record, batch, ct) is null)
            return await RefuseAsync(db, record, ct);
        foreach (var action in batch.Actions)
            if (!await DescriptorMatchesAsync(record.ConnectionId, action, ct))
            {
                var refused = await RefuseAsync(db, record, ct);
                return refused.Status == HomeConfirmStatus.NotSent ? new(HomeConfirmStatus.OfferChanged) : refused;
            }

        if (record.ExpiresAt <= time.GetUtcNow()) return new(HomeConfirmStatus.NoSuchOffer);
        record.Claim(time.GetUtcNow());
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return new(HomeConfirmStatus.AlreadyUsed); }

        var outcomes = new List<HomeTargetOutcome>();
        foreach (var action in batch.Actions)
            outcomes.Add(await PerformActionAsync(asker, record, batch, action, current, ct));

        var authorized = await BatchConnectionAsync(asker, record, batch, CancellationToken.None) is not null
            && await current(CancellationToken.None);
        var status = outcomes.All(outcome => outcome.Status == HomeConfirmStatus.Done) ? HomeConfirmStatus.Done
            : outcomes.All(outcome => outcome.Status == HomeConfirmStatus.NotSent) ? HomeConfirmStatus.NotSent
            : HomeConfirmStatus.ResultUnknown;
        record.Complete(status == HomeConfirmStatus.Done ? HomeActionRecord.Done
            : status == HomeConfirmStatus.NotSent ? HomeActionRecord.NotSent : HomeActionRecord.Unknown,
            time.GetUtcNow(), null, null, JsonSerializer.Serialize(outcomes));
        await db.SaveChangesAsync(CancellationToken.None);
        return new(status, Targets: authorized ? outcomes : null);
    }

    private async Task<bool> DescriptorMatchesAsync(Guid connectionId, HomePreparedAction action, CancellationToken ct)
    {
        var current = await sending.DiscoverAsync(connectionId, action.EntityId, ct);
        return current.Any(item => item.Operation == action.Operation &&
            HomeActionArguments.Definition(item) == action.Definition);
    }

    private async Task<HomeTargetOutcome> PerformActionAsync(HomeAsker asker, HomeActionRecord record, Batch batch,
        HomePreparedAction action, Func<CancellationToken, Task<bool>> current, CancellationToken ct)
    {
        var notSent = new HomeTargetOutcome(action.Label, HomeConfirmStatus.NotSent);
        try
        {
            if (ct.IsCancellationRequested || record.ExpiresAt <= time.GetUtcNow() ||
                !await DescriptorMatchesAsync(record.ConnectionId, action, ct) ||
                await BatchConnectionAsync(asker, record, batch, ct) is null || !await current(ct) || record.ExpiresAt <= time.GetUtcNow())
                return notSent;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return notSent;
        }

        var unknown = new HomeTargetOutcome(action.Label, HomeConfirmStatus.ResultUnknown);
        var sentAt = time.GetUtcNow();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(options.Value.SendTimeout);
        try
        {
            if (await sending.SendDiscoveredAsync(record.ConnectionId, action, timeout.Token) == HomeSendResult.Rejected)
                return notSent;
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or TimeoutException)
        {
            return unknown;
        }

        try
        {
            for (var attempt = 0; attempt < Math.Max(1, options.Value.ReportAttempts) && !ct.IsCancellationRequested; attempt++)
            {
                if (attempt > 0 && options.Value.ReportInterval > TimeSpan.Zero)
                    await Task.Delay(options.Value.ReportInterval, time, ct);
                if (await BatchConnectionAsync(asker, record, batch, ct) is null || !await current(ct)) return unknown;
                if (await sending.ReadDiscoveredResultAsync(record.ConnectionId, action, sentAt, ct) is { } reported)
                    return new(action.Label, HomeConfirmStatus.Done, reported);
            }
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or TimeoutException)
        {
            return unknown;
        }
        return unknown;
    }
}
