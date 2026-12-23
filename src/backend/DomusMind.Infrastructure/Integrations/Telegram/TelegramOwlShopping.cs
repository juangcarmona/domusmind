using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Lists;
using Microsoft.EntityFrameworkCore;
using static DomusMind.Application.Features.Chats.Telegram.TelegramFamilyIntent;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed partial class TelegramShoppingActions
{
    private static readonly string[] OwlContinuationKinds = ["shopping.add", "shopping.purchase", "shopping.pending"];
    private static readonly string[] OwlFamilyKinds = ["agenda.create", "shopping.create", .. OwlContinuationKinds];

    private async Task<TelegramProducedAnswer?> ProduceOwlAsync(TelegramExecutionRecord execution,
        AuthorizedTelegramShopping proof, string text, DateTime askedAt, Guid? replyTo, CancellationToken ct,
        TelegramOwlChoice? choice = null, Guid? previousId = null, bool agendaOnly = false)
    {
        if (owl is null || owlReceipts is null || text.Length is < 1 or > 420 || text.Any(char.IsControl)) return null;
        if (!await owlReceipts.ReconcileAsync(execution, ct))
            return FamilyReply("Aún estoy actualizando la última compra. Vuelve a intentarlo en unos instantes.");
        var date = await familyActions!.HouseholdDateAsync(execution.FamilyId, askedAt, ct);
        var kinds = agendaOnly ? ["agenda.create"] : replyTo is not null ? OwlContinuationKinds : OwlFamilyKinds;
        var turn = await owl.TurnAsync(TelegramOwlSubject.From(execution), execution.Id, text, date, kinds, replyTo, choice, ct);
        var fresh = await authority.CurrentAsync(execution, true, ct);
        if (fresh is null || fresh.Pairing.Revision != proof.Pairing.Revision) return null;
        if (turn is null || turn.Status == "unavailable") return FamilyReply("Owl no está disponible en este momento.");
        var receipt = new TelegramOwlCompletion(turn.Id, execution.ReceivedAtUtc, "read");
        if (turn.Status == "resumed")
        {
            var name = (turn.Intent as ResumeShopping)?.ListName;
            if (name is not null && !name.Equals(TelegramFamilyActionPlanning.ShoppingResumeName(text), StringComparison.OrdinalIgnoreCase))
                return FamilyReply("Indica el nombre de la lista de compra.");
            return await OwlReadShoppingAsync(execution, fresh, receipt, name, turn.Target, pending: false, ct, previousId);
        }
        if (turn.Status == "clarify" && turn.Reason == "choose_topic")
            return await OfferOwlTopicsAsync(execution, fresh, receipt, text, turn.Choices, ct, previousId);

        var operation = TelegramFamilyActionPlanning.BindAgenda(text, date,
            turn.Intent ?? (turn.Reason is { } reason ? new Clarify(reason) : new Unsupported()));
        if (replyTo is null && choice is null && operation is (AddShoppingProducts { ListName: null }
                or PurchaseShoppingProducts { ListName: null } or ReadPendingShopping { ListName: null })
            && await owlReceipts.HasUnacknowledgedFocusAsync(execution, ct))
            return FamilyReply("No pude actualizar el contexto de la compra. Indica el nombre de la lista.");
        if (operation is ReadPendingShopping pending)
            return await OwlReadShoppingAsync(execution, fresh, receipt, pending.ListName, turn.Target, pending: true, ct, previousId);
        if (operation is AddShoppingProducts or PurchaseShoppingProducts)
        {
            var named = operation is AddShoppingProducts add ? add.ListName : ((PurchaseShoppingProducts)operation).ListName;
            if (named is null && (turn.Target is null || !await IsLiveOwlTargetAsync(execution, turn.Target, ct)))
                return UnavailableTopic(receipt);
            return await PlanShoppingAsync(execution, fresh, operation, text, named is null ? turn.Target!.ResourceId : null,
                ct, previousId, receipt, preferExplicit: true);
        }
        if (operation is CreateShoppingList { Name: { } title } && ValidName(title.Trim(), 200))
            return await OfferOwlFamilyAsync(execution, fresh, new(ListName: title.Trim(), Owl: receipt), ct, previousId);
        if (operation is CreateSelfAgendaEvent agenda)
            return await OfferOwlFamilyAsync(execution, fresh, new(Agenda: agenda, Owl: receipt), ct, previousId);
        if (operation is ClarifyTime times)
            return await OfferOwlClockAsync(execution, fresh, text, askedAt, times, receipt, ct, previousId);
        if (turn.Reason == "unknown_reply")
            return FamilyReply("No puedo recuperar la lista de ese mensaje. Indica el nombre de la lista.");
        if (turn.Reason == "missing_list") return FamilyReply("¿En qué lista? Indica el nombre de la lista de compra.");
        return FamilyReply(TelegramFamilyActionPlanning.Explain(operation));
    }

    private async Task<TelegramProducedAnswer?> OfferOwlClockAsync(TelegramExecutionRecord execution, AuthorizedTelegramShopping proof,
        string text, DateTime askedAt, ClarifyTime times, TelegramOwlCompletion receipt, CancellationToken ct, Guid? previousId)
    {
        if (TelegramFamilyActionPlanning.ReplaceAmbiguousHour(text, times.First, times.Second, times.First) is null)
            return FamilyReply("Indica la hora completa en formato de 24 horas.");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var current = await LockAndCheckAsync(execution, proof, ct);
        if (current is null) return null;
        var previous = await LiveOwlPromptAsync(execution, current, previousId, ct);
        if (previousId is not null && previous is null) return null;
        var (_, expires) = await RecordOfferAsync(tx, execution, current, Guid.Empty,
            new(Clarification: new(text, askedAt, times.First, times.Second, UseOwl: true), Owl: receipt), ct, previous);
        var first = TelegramFamilyActionPlanning.FormatClock(times.First);
        var second = TelegramFamilyActionPlanning.FormatClock(times.Second);
        return FamilyReply($"¿A las {first} o a las {second}? Puedes elegir aquí o responder con la hora.",
            expires: expires, isTimePrompt: true,
            buttons: [Option(execution, first, first), Option(execution, second, second), Option(execution, "Cancelar", "x")]);
    }

    private async Task<TelegramProducedAnswer?> OfferOwlFamilyAsync(TelegramExecutionRecord execution,
        AuthorizedTelegramShopping proof, ProposalBody body, CancellationToken ct, Guid? previousId)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var current = await LockAndCheckAsync(execution, proof, ct);
        if (current is null) return null;
        var previous = await LiveOwlPromptAsync(execution, current, previousId, ct);
        if (previousId is not null && previous is null) return null;
        return await OfferFamilyAsync(tx, execution, current, body, ct, previous);
    }

    private async Task<TelegramShoppingProposal?> LiveOwlPromptAsync(TelegramExecutionRecord execution, AuthorizedTelegramShopping current,
        Guid? previousId, CancellationToken ct)
    {
        if (previousId is not { } id) return null;
        var previous = await db.Set<TelegramShoppingProposal>().SingleOrDefaultAsync(p => p.Id == id, ct);
        return previous is not null && previous.BelongsTo(execution, current.Binding) && previous.DecisionExecutionId is null
            && previous.ExpiresAtUtc > clock.GetUtcNow().UtcDateTime ? previous : null;
    }

    private async Task<TelegramProducedAnswer?> OfferOwlTopicsAsync(TelegramExecutionRecord execution,
        AuthorizedTelegramShopping proof, TelegramOwlCompletion receipt, string text, TelegramOwlTarget[] targets, CancellationToken ct,
        Guid? previousId)
    {
        var access = await CurrentShoppingReadAsync(execution, ct);
        if (access is null) return FamilyReply("No tienes acceso a las listas compartidas desde este grupo.");
        var options = new List<ShoppingTarget>();
        var evidence = new List<TelegramShoppingEvidence>();
        foreach (var target in targets)
        {
            if (!Covers(access.Scope, target.ResourceId)
                || !await owlReceipts!.KnowsShoppingResourceAsync(execution, target.ResourceId, ct)) continue;
            var currentName = await LiveOwlListNameAsync(execution, target.ResourceId, ct);
            if (currentName is not null)
            {
                options.Add(new(target.TopicId, currentName));
                evidence.Add(new(target.ResourceId, currentName, RequiresListsRead: true));
            }
        }
        if (options.Count == 0) return FamilyReply("No quedan listas disponibles entre esas opciones. Indica el nombre de la lista de compra.");
        if (options.Count > ShoppingChoiceLimit)
            return FamilyReply("Hay varias listas posibles. Indica el nombre de la lista de compra.");

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var current = await LockAndCheckAsync(execution, proof, ct);
        if (current is null) return null;
        var previous = await LiveOwlPromptAsync(execution, current, previousId, ct);
        if (previousId is not null && previous is null) return null;
        var (_, expires) = await RecordOfferAsync(tx, execution, current, Guid.Empty,
            new(Choice: new(null, options.ToArray()), ShoppingRequestText: text, Owl: receipt, OwlTopicChoice: true), ct, previous);
        return FamilyReply("¿A qué lista de compra te refieres?", expires: expires, evidence: evidence,
            buttons: [.. options.Select((item, index) => Option(execution,
                $"{index + 1}. {ButtonTitle(item.Name)}", $"{index + 1}")), Option(execution, "Cancelar", "x")]);
    }

    private async Task<bool> IsLiveOwlTargetAsync(TelegramExecutionRecord execution, TelegramOwlTarget target, CancellationToken ct) =>
        await owlReceipts!.KnowsShoppingResourceAsync(execution, target.ResourceId, ct)
        && string.Equals(target.Name, await LiveOwlListNameAsync(execution, target.ResourceId, ct), StringComparison.OrdinalIgnoreCase);

    private Task<string?> LiveOwlListNameAsync(TelegramExecutionRecord execution, Guid id, CancellationToken ct) =>
        ShoppingLists(execution.FamilyId).Where(list => list.Id == ListId.From(id)).Select(list => list.Name.Value).SingleOrDefaultAsync(ct);

    private async Task<AuthorizedTelegramRead?> CurrentShoppingReadAsync(TelegramExecutionRecord execution, CancellationToken ct)
    {
        if (readAuthority is null) return null;
        var now = clock.GetUtcNow().UtcDateTime;
        var candidates = await db.Set<TelegramReadGrantRecord>().AsNoTracking()
            .Where(x => x.PairingId == execution.PairingId && x.FamilyId == execution.FamilyId && x.RevokedAtUtc == null
                && x.PairingGeneration == execution.PairingGeneration && (x.ExpiresAtUtc == null || x.ExpiresAtUtc > now))
            .OrderBy(x => x.ExpiresAtUtc != null).ToListAsync(ct);
        foreach (var grant in candidates)
            if (TelegramReadScope.Parse(grant)?.Allows("Lists") == true
                && await readAuthority.AuthorizeAsync(grant.Id, execution.BindingId, ct) is { } authorized
                && authorized.Pairing.EvidenceEpoch == execution.StreamEpoch && authorized.Grant.Revision == grant.Revision)
                return authorized;
        return null;
    }

    private async Task<TelegramProducedAnswer?> OwlReadShoppingAsync(TelegramExecutionRecord execution, AuthorizedTelegramShopping proof,
        TelegramOwlCompletion receipt, string? explicitName, TelegramOwlTarget? target, bool pending, CancellationToken ct,
        Guid? previousId = null)
    {
        var access = await CurrentShoppingReadAsync(execution, ct);
        if (access is null || readContext is null) return FamilyReply("No tienes acceso a las listas compartidas desde este grupo.");
        if (explicitName is null && (target is null || !await IsLiveOwlTargetAsync(execution, target, ct)))
            return UnavailableTopic(receipt);
        var lists = ShoppingLists(execution.FamilyId, explicitName ?? (!pending ? target?.Name : null));
        if (!access.Scope.AllSharedResources)
        {
            var allowed = access.Scope.ResourceIds.Select(ListId.From).ToArray();
            lists = lists.Where(list => allowed.Contains(list.Id));
        }
        if (explicitName is null && pending && target is not null)
            lists = lists.Where(list => list.Id == ListId.From(target.ResourceId));

        var matches = await lists.OrderBy(list => list.Id).Take(ShoppingChoiceLimit + 1)
            .Select(list => new ShoppingTarget(list.Id.Value, list.Name.Value)).ToArrayAsync(ct);
        if (matches.Length > 1 && matches.Length <= ShoppingChoiceLimit)
            return await OfferOwlReadChoicesAsync(execution, proof, receipt, matches, pending, ct, previousId);
        if (matches.Length != 1 || explicitName is null && target is not null
            && (target.ResourceId != matches[0].Id || !target.Name.Equals(matches[0].Name, StringComparison.OrdinalIgnoreCase)))
            return explicitName is not null ? FamilyReply("No encuentro esa lista de compra entre las listas compartidas disponibles.")
                : UnavailableTopic(receipt);
        if (previousId is { } promptId)
            return await ResolveOwlReadChoiceAsync(execution, proof, promptId, receipt, matches[0], pending, ct);
        return await RenderOwlShoppingReadAsync(execution, access, receipt, matches[0], pending, ct);
    }

    private async Task<TelegramProducedAnswer?> OfferOwlReadChoicesAsync(TelegramExecutionRecord execution, AuthorizedTelegramShopping proof,
        TelegramOwlCompletion receipt, ShoppingTarget[] matches, bool pending, CancellationToken ct, Guid? previousId)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var current = await LockAndCheckAsync(execution, proof, ct);
        if (current is null) return null;
        var previous = await LiveOwlPromptAsync(execution, current, previousId, ct);
        if (previousId is not null && previous is null) return null;
        var (_, expires) = await RecordOfferAsync(tx, execution, current, Guid.Empty,
            new(Choice: new(null, matches), Owl: receipt, OwlPendingRead: pending), ct, previous);
        return FamilyReply("Hay varias listas con ese nombre. ¿Cuál quieres usar?", expires: expires,
            evidence: matches.Select(item => new TelegramShoppingEvidence(item.Id, item.Name, RequiresListsRead: true)).ToArray(),
            buttons: [.. matches.Select((item, index) => Option(execution,
                $"{index + 1}. {ButtonTitle(item.Name)}", $"{index + 1}")), Option(execution, "Cancelar", "x")]);
    }

    private async Task<TelegramProducedAnswer?> ResolveOwlReadChoiceAsync(TelegramExecutionRecord execution, AuthorizedTelegramShopping proof,
        Guid promptId, TelegramOwlCompletion receipt, ShoppingTarget chosen, bool pending, CancellationToken ct)
    {
        var access = await CurrentShoppingReadAsync(execution, ct);
        if (access is null || !Covers(access.Scope, chosen.Id) || await LiveOwlListNameAsync(execution, chosen.Id, ct) != chosen.Name)
            return UnavailableTopic(receipt);
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            var current = await LockAndCheckAsync(execution, proof, ct);
            if (current is null) return null;
            var previous = await LiveOwlPromptAsync(execution, current, promptId, ct);
            if (previous is null) return null;
            previous.DecisionExecutionId = execution.Id;
            previous.Ciphertext = null;
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        bodies.Forget(promptId);
        return await RenderOwlShoppingReadAsync(execution, access, receipt, chosen, pending, ct);
    }

    private async Task<TelegramProducedAnswer?> RenderOwlShoppingReadAsync(TelegramExecutionRecord execution, AuthorizedTelegramRead access,
        TelegramOwlCompletion receipt, ShoppingTarget selected, bool pending, CancellationToken ct)
    {
        var message = $"Seguimos con «{SingleLine(selected.Name)}».";
        if (pending)
        {
            var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(execution.SourceSentAtUtc, access.Scope.TimeZone));
            var projection = await readContext!.ReadAsync(access with
            { Scope = access.Scope with { AllSharedResources = false, ResourceIds = [selected.Id] } },
                new("Lists", day, day, false, false, null, PendingShopping: true), ct);
            message = TelegramAnswerText.RenderPendingShopping(projection);
        }
        return FamilyReply(message, evidence: [new(selected.Id, selected.Name, RequiresListsRead: true)],
            buttons: OpenLink("Abrir lista", ListUrl(selected.Id))) with
        { Owl = receipt with { ResourceId = selected.Id, ResourceName = selected.Name } };
    }

    private static TelegramProducedAnswer UnavailableTopic(TelegramOwlCompletion receipt) =>
        FamilyReply("La lista ya no está disponible para esta consulta. Indica el nombre de otra lista.") with
        { Owl = receipt with { Outcome = "target_unavailable", ResourceId = null, ResourceName = null } };
}
