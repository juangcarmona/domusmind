using System.Data.Common;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Notifications;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Application.Abstractions.Calendar;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Tasks.Contracts;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed partial class TelegramShoppingActions(DomusMindDbContext db, TelegramShoppingAuthority authority,
    TelegramStreamStore streams, TelegramProcessIdentity process, ITelegramTransientBodies bodies,
    ICommandDispatcher commands, IShoppingLists shopping, IListWriter listWriter, ICalendarWriter calendarWriter,
    ICalendarPlanReader calendarPlans, IPlanReminderReader planReminders, IHouseholdReader household, ITelegramPublicLinks links, TimeProvider clock, IHouseholdProposalAdmission proposals,
    ITaskReader tasks, ICalendarExternalEntryReader calendars, TelegramReadAuthority? readAuthority = null,
    IListChangePublisher? openLists = null) : ITelegramShoppingActions
{
    private const string Producer = "DomusMind · Compra";
    private const string ItemPurpose = "shopping-proposal";
    private const string InvalidProposal = "El código no está vigente para tu cuenta y este grupo. Pide una nueva propuesta si aún la necesitas.";
    private const string AlreadyUsed = "Ese código ya se usó. Revisa la lista de compra.";

    public async Task<TelegramProducedAnswer?> ProduceAsync(TelegramExecutionRecord execution, string original, CancellationToken ct)
    {
        var proof = await authority.CurrentAsync(execution, true, ct);
        if (proof is null) return null;
        if (execution.IsFamilyAction)
        {
            var words = PlanText.In((await household.GetSettingsAsync(execution.FamilyId, ct))?.PrimaryLanguageCode);
            return await ProduceFamilyActionAsync(execution, proof, words.Decision(original) ?? original, ct);
        }
        return null;
    }

    private async Task<(string Code, DateTime Expires)> RecordOfferAsync(IDbContextTransaction tx, TelegramExecutionRecord execution,
        AuthorizedTelegramShopping current, Guid listId, ProposalBody body, CancellationToken ct,
        TelegramShoppingProposal? previousPrompt = null)
    {
        var proposal = NewProposal(execution, current, listId, out var code);
        proposal.Ciphertext = bodies.Protect(proposal.Id, ItemPurpose,
            JsonSerializer.Serialize(body), proposal.ExpiresAtUtc);
        db.Set<TelegramShoppingProposal>().Add(proposal);
        if (previousPrompt is not null)
        {
            previousPrompt.DecisionExecutionId = execution.Id;
            previousPrompt.Ciphertext = null;
        }
        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch
        {
            bodies.Forget(proposal.Id);
            throw;
        }

        if (previousPrompt is not null) bodies.Forget(previousPrompt.Id);
        return (code, proposal.ExpiresAtUtc);
    }

    private TelegramShoppingProposal NewProposal(TelegramExecutionRecord execution, AuthorizedTelegramShopping current,
        Guid listId, out string code)
    {
        code = Convert.ToHexString(RandomNumberGenerator.GetBytes(8));
        return new()
        {
            Id = Guid.NewGuid(), OriginExecutionId = execution.Id, PairingId = execution.PairingId,
            FamilyId = execution.FamilyId, BotId = execution.BotId, ChatId = execution.ChatId,
            PairingGeneration = execution.PairingGeneration, ConsentRevision = execution.GrantRevision,
            StreamEpoch = execution.StreamEpoch, BindingId = current.Binding.Id, BindingRevision = current.Binding.Revision,
            UserId = current.Binding.UserId, PersonId = current.Binding.PersonId, ListId = listId,
            IsFamilyAction = execution.IsFamilyAction,
            CodeDigest = Digest(code), ExpiresAtUtc = clock.GetUtcNow().UtcDateTime.Add(FamilyPlanPlanning.OfferLifetime),
        };
    }

    private async Task<TelegramProducedAnswer> RemovalDeniedAsync(Guid familyId, CancellationToken ct)
    {
        var language = (await household.GetSettingsAsync(familyId, ct))?.PrimaryLanguageCode;
        return FamilyReply(language?.Split('-', '_')[0].ToLowerInvariant() switch
        {
            "de" => "Du darfst diese Änderung nicht vornehmen.",
            "es" => "No tienes permiso para hacer ese cambio.",
            "fr" => "Tu n’as pas le droit de faire ce changement.",
            "it" => "Non hai il permesso di fare questa modifica.",
            "ja" => "この変更を行う権限がありません。",
            "zh" => "你没有权限进行这项更改。",
            _ => "You don’t have permission to make that change."
        });
    }

    private async Task<TelegramProducedAnswer?> DecideAsync(TelegramExecutionRecord execution, AuthorizedTelegramShopping proof,
        string? code, bool cancel, CancellationToken ct, Guid? origin = null)
    {
        var digest = code is null ? null : Digest(code);
        try
        {
            return await CommitDecisionAsync(execution, proof, digest, origin, cancel, ct);
        }
        catch (CalendarException ex)
        {
            var words = PlanText.In((await household.GetSettingsAsync(execution.FamilyId, ct))?.PrimaryLanguageCode);
            return FamilyReply(ex.Code == CalendarErrorCode.AccessDenied ? words.Adult : words.Unavailable);
        }
        catch (ListException ex) when (ex.Code == ListErrorCode.AccessDenied)
        {
            db.ChangeTracker.Clear();
            return await RemovalDeniedAsync(execution.FamilyId, ct);
        }
        catch (Exception ex) when (ex is DbException or IOException or TimeoutException)
        {
            // A lost PostgreSQL response can hide a committed item. Read the consumption
            // marker in a new transaction context and never repeat the write.
            db.ChangeTracker.Clear();
            var proposal = await db.Set<TelegramShoppingProposal>().AsNoTracking()
                .SingleOrDefaultAsync(x => origin != null ? x.OriginExecutionId == origin : x.CodeDigest == digest, ct);
            if (proposal is null || !proposal.BelongsTo(execution, proof.Binding)) return null;
            if (proposal.DecisionExecutionId != execution.Id)
                return proposal.IsFamilyAction ? FamilyReply("No pude verificar el resultado. Revisa Agenda o Listas en DomusMind antes de volver a pedirlo.")
                    : Reply("No se pudo confirmar el resultado del alta. Revisa la lista antes de volver a proponer el artículo.",
                    ListUrl(proposal.ListId), [new(proposal.ListId, null)]);

            bodies.Forget(proposal.Id);
            if (proposal.ShoppingResult is not null) openLists?.Publish(proposal.ListId);
            if (proposal.ShoppingItemIds is not null) return await RecoverShoppingBatchAsync(execution, proposal, ct);
            if (proposal.CreatedPlanId is not null) return await RecoverAgendaAsync(proposal, ct);
            if (proposal.IsFamilyAction)
                return proposal.ListId == Guid.Empty ? FamilyReply("Revisa el resultado en DomusMind.")
                    : ListCreated(execution, proposal.ListId, await ShoppingListNameAsync(proposal.FamilyId, proposal.ListId, ct));
            return proposal.AddedItemId is not null
                ? Reply("El artículo quedó añadido a la lista de compra.", ListUrl(proposal.ListId), [new(proposal.ListId, null)])
                : Reply("La propuesta se canceló.");
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }

    private async Task<TelegramProducedAnswer?> CommitDecisionAsync(TelegramExecutionRecord execution,
        AuthorizedTelegramShopping proof, string? digest, Guid? origin, bool cancel, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var current = await LockAndCheckAsync(execution, proof, ct);
        if (current is null) return null;
        var proposal = await db.Set<TelegramShoppingProposal>().SingleOrDefaultAsync(x => origin != null ? x.OriginExecutionId == origin : x.CodeDigest == digest, ct);
        if (proposal is null || !proposal.BelongsTo(execution, current.Binding)) return Reply(InvalidProposal);
        if (origin is not null && proposal.DecisionExecutionId is not null) return null;
        if (origin is not null && proposal.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime)
        {
            await ConsumeOfferAsync(tx, execution, proposal, ct);
            return FamilyReply(PlanText.In((await household.GetSettingsAsync(execution.FamilyId, ct))?.PrimaryLanguageCode).Expired);
        }
        if (proposal.DecisionExecutionId is not null) return proposal.IsFamilyAction
            ? FamilyReply("Ese código ya se usó. Revisa el resultado en DomusMind.") : Reply(AlreadyUsed);
        if (proposal.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime) return Reply(InvalidProposal);

        if (!cancel && !await proposals.LockDecisionAsync(execution.FamilyId, tx.GetDbTransaction(), ct))
            return Reply("Los agentes del hogar están detenidos. La propuesta no se ha aplicado.");

        var deliveryAuthority = execution;
        var proposed = ReadOffer(proposal);
        TelegramProducedAnswer? answer;
        if (cancel)
        {
            answer = proposed?.Change is not null
                ? FamilyReply(PlanText.In((await household.GetSettingsAsync(execution.FamilyId, ct))?.PrimaryLanguageCode).Declined)
                : proposal.IsFamilyAction ? FamilyReply("Cancelado.") : Reply("La propuesta se canceló.");
        }
        else
        {
            if (proposed is null || proposed.NeedsEnd || proposed.Choice is not null || proposed.Options is not null
                || proposed.ApprovesPolicy != execution.IsFamilyPolicyRequest) return Reply(InvalidProposal);
            if ((proposed.ConversationGrantId ?? proposed.Batch?.ConversationGrantId) is { } grantId)
            {
                if (readAuthority is null || await readAuthority.AuthorizeAsync(grantId, execution.BindingId, ct) is not
                    { Grant.AllowInference: true } granted || granted.Pairing.Id != execution.PairingId
                    || !granted.Scope.Allows(proposed.Agenda is null && proposed.Change is null ? "Lists" : "Agenda")) return Reply(InvalidProposal);
            }
            if (proposed.Change is not null)
            {
                if (proposed.Target is not { } target || (proposed.ApprovesPolicy
                    ? proposed.DisclosureRevision : current.Pairing.FamilyActionDisclosureRevision)
                    != TelegramShoppingAuthority.CurrentFamilyActionDisclosure) return Reply(InvalidProposal);
                var latest = await calendarWriter.LockPlanAsync(execution.FamilyId, target.Id, tx.GetDbTransaction(), ct);
                if (latest is null || latest.IsCancelled)
                {
                    await ConsumeOfferAsync(tx, execution, proposal, ct);
                    return FamilyReply(PlanText.In((await household.GetSettingsAsync(execution.FamilyId, ct))?.PrimaryLanguageCode).Unavailable);
                }
                if (JsonSerializer.Serialize(latest) != JsonSerializer.Serialize(target))
                    return await OfferPlanChangeAsync(tx, execution, current, proposed, ct, proposal, latest, changed: true);
                if (proposed.Change.Date.HasValue)
                {
                    var members = await household.GetMembersAsync(execution.FamilyId, ct) ?? [];
                    var words = PlanText.In((await household.GetSettingsAsync(execution.FamilyId, ct))?.PrimaryLanguageCode);
                    var conflicts = await ConflictLinesAsync(latest, proposed.Change, members, words, ct);
                    if (!conflicts.SequenceEqual(proposed.ConflictLines ?? []))
                        return await OfferPlanChangeAsync(tx, execution, current, proposed, ct, proposal, latest, changed: true);
                }
            }
            if (proposed.ApprovesPolicy)
            {
                if (!current.ActorIsManager || proposed.DisclosureRevision is TelegramShoppingAuthority.ShoppingDisclosure)
                    return Reply(InvalidProposal);
                if (proposed.Batch is not null && (await ShoppingPreviewScopesAsync(execution, ct)).Length == 0) return null;
                await commands.Dispatch(new SetTelegramShoppingConsentCommand(execution.FamilyId, current.Binding.UserId,
                    new(execution.PairingId, execution.PairingGeneration, execution.GrantRevision, true,
                        FamilyActions: true, DisclosureRevision: proposed.DisclosureRevision
                            ?? TelegramShoppingAuthority.ListAndPlanDisclosure),
                    HonorLegacyOffer: proposed.DisclosureRevision is null), ct);
                deliveryAuthority = await db.Set<TelegramExecutionRecord>().SingleAsync(item => item.Id == execution.Id, ct);
                deliveryAuthority.GrantRevision++;
                deliveryAuthority.IsFamilyPolicyRequest = false;
            }
            if (proposed.Change is { } change && proposal.IsFamilyAction)
            {
                answer = await ApplyPlanChangeAsync(current, proposal, proposed.Target!, change, deliveryAuthority.GrantRevision, ct);
            }
            else if (proposed.Agenda is { } agenda && proposal.IsFamilyAction)
            {
                answer = await CreateAgendaAsync(execution, current, proposal, agenda, proposed.ParticipantIds,
                    proposed.ShownOverlaps ?? [], ct);
                if (proposal.CreatedPlanId is not null && proposed.ParticipantIds?.Any(id => id != current.Binding.PersonId) == true)
                    proposal.PlanNoticeRevision = deliveryAuthority.GrantRevision;
            }
            else if (proposal.IsFamilyAction && proposed.Batch is { })
            {
                if (!proposed.ApprovesPolicy && !TelegramShoppingAuthority.CanChangeShoppingProducts(current.Pairing)) return null;
                answer = await CommitShoppingBatchAsync(execution, current, proposal, proposed, ct);
                if (proposal.ShoppingResult is null) return answer;
            }
            else if (proposal.IsFamilyAction && proposed.ListName is { } name)
            {
                answer = await CreateListAsync(execution, current, proposal, name, ct);
            }
            else if (proposed.Item is not null && !proposal.IsFamilyAction)
            {
                answer = await AddItemAsync(execution, current, proposal, proposed, ct);
                if (answer is null || proposal.AddedItemId is null) return answer;
            }
            else return Reply(InvalidProposal);
        }
        proposal.DecisionExecutionId = execution.Id;
        proposal.Ciphertext = null;
        await db.SaveChangesAsync(ct);
        var now = clock.GetUtcNow().UtcDateTime;
        if (proposal.ExpiresAtUtc <= now || await authority.CurrentAsync(deliveryAuthority, false, ct) is null
            || !await db.Set<TelegramStreamRecord>().AnyAsync(x => x.BotId == execution.BotId
                && x.OwnerId == process.Id && x.Epoch == execution.StreamEpoch && x.LeaseExpiresAtUtc > now, ct)) return null;
        await tx.CommitAsync(ct);
        bodies.Forget(proposal.Id);
        if (proposal.ShoppingResult is not null || proposal.AddedItemId is not null) openLists?.Publish(proposal.ListId);
        return answer;
    }

    private async Task<TelegramProducedAnswer?> AddItemAsync(TelegramExecutionRecord execution,
        AuthorizedTelegramShopping current, TelegramShoppingProposal proposal, ProposalBody proposed, CancellationToken ct)
    {
        await shopping.LockAsync(ListsSession() ?? throw new InvalidOperationException("A shopping decision needs an open transaction."),
            proposal.ListId, null, ct);
        var list = await ShoppingListNameAsync(execution.FamilyId, proposal.ListId, ct);
        if (list is null || list != proposed.ListName)
            return Reply("Esa lista de compra cambió o ya no está disponible. Pide una nueva propuesta.");
        if (proposal.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime
            || await authority.CurrentAsync(execution, false, ct) is null) return null;

        var added = await listWriter.AddItemAsync(proposal.ListId, proposed.Item!, null, null,
            current.Binding.PersonId, current.Binding.UserId, execution.FamilyId, ct);
        proposal.AddedItemId = added.ItemId;
        return Reply($"Añadí «{SingleLine(added.Name)}» a «{SingleLine(list)}».", ListUrl(proposal.ListId),
            [new(proposal.ListId, list)]);
    }

    private async Task ConsumeOfferAsync(IDbContextTransaction tx, TelegramExecutionRecord execution,
        TelegramShoppingProposal proposal, CancellationToken ct)
    {
        proposal.DecisionExecutionId = execution.Id;
        proposal.Ciphertext = null;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        bodies.Forget(proposal.Id);
    }

    private async Task<AuthorizedTelegramShopping?> LockAndCheckAsync(TelegramExecutionRecord execution,
        AuthorizedTelegramShopping proof, CancellationToken ct)
    {
        var stream = await streams.LockAsync(execution.BotId, ct);
        var now = clock.GetUtcNow().UtcDateTime;
        if (!streams.Owns(stream, process.Id, execution.StreamEpoch) || !stream.IsContinuous
            || !(stream.LastPollAtUtc >= now.AddSeconds(-60))) return null;

        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT id FROM telegram_pairings WHERE id = {execution.PairingId} FOR UPDATE", ct);
        await TelegramAuthorityRows.LockAsync(db, execution.FamilyId, proof.Roster,
            [proof.Pairing.ManagerUserId, execution.IsFamilyPolicyRequest ? proof.Binding.UserId
                : TelegramShoppingAuthority.Authorizer(proof.Pairing, execution.IsFamilyAction)!.Value], ct);
        var current = await authority.CurrentAsync(execution, false, ct);
        if (current is null || current.Pairing.Revision != proof.Pairing.Revision) return null;
        return await db.Set<TelegramExecutionRecord>().AnyAsync(x => x.Id == execution.Id && x.State == "Producing"
            && x.ProcessOwnerId == process.Id && x.ClaimExpiresAtUtc > now && x.BodyExpiresAtUtc > now, ct)
            ? current : null;
    }

    public async Task<bool> IsEvidenceCurrentAsync(TelegramExecutionRecord execution, IReadOnlyList<TelegramShoppingEvidence>? evidence,
        CancellationToken ct)
    {
        if (evidence is null || evidence.Count == 0) return true;
        var now = clock.GetUtcNow().UtcDateTime;
        if (evidence.Any(x => x.OfferExpiresAtUtc <= now)) return false;
        var ids = evidence.Select(x => x.ListId).Distinct().ToArray();
        var rows = await FindShoppingAsync(execution.FamilyId, ct, allowed: ids);
        var names = rows.ToDictionary(x => x.Id, x => x.Name);
        if (evidence.Any(x => !names.TryGetValue(x.ListId, out var name)
            || x.DisplayName is not null && x.DisplayName != name)) return false;
        if (evidence.Any(x => x.RequiresListsRead))
        {
            if ((await ShoppingPreviewScopesAsync(execution, ct, verifyAuthority: true)).Length == 0) return false;
        }
        foreach (var item in evidence.Where(x => x.ItemIds is { Count: > 0 }))
        {
            var expected = item.ItemIds!.ToArray();
            var present = await shopping.CountItemsAsync(execution.FamilyId, item.ListId, expected, item.Purchased, ct);
            if (present != expected.Length) return false;
        }
        return true;
    }

    private ListsSession? ListsSession() => db.Database.CurrentTransaction is { } transaction
        ? new ListsSession(db.Database.GetDbConnection(), transaction.GetDbTransaction()) : null;

    private async Task<IReadOnlyList<ShoppingListSummary>> FindShoppingAsync(Guid familyId, CancellationToken ct,
        string? exact = null, string? name = null, IReadOnlyCollection<Guid>? allowed = null, Guid? only = null,
        int take = int.MaxValue) =>
        await shopping.FindAsync(new ShoppingListQuery(familyId, exact, name, allowed, only, take), ListsSession(), ct);

    private async Task<string?> ShoppingListNameAsync(Guid familyId, Guid listId, CancellationToken ct) =>
        (await FindShoppingAsync(familyId, ct, only: listId, take: 1)).SingleOrDefault()?.Name;

    private static string Digest(string code) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code)));
    private static string SingleLine(string value) => TelegramAnswerText.SingleLine(value).Replace('\u2028', ' ').Replace('\u2029', ' ');
    private string? ListUrl(Guid id) => links.InboxCaptureUrl is { } url ? new Uri(new Uri(url), $"lists/{id:D}").AbsoluteUri : null;
    private static TelegramProducedAnswer Reply(string text, string? url = null,
        IReadOnlyList<TelegramShoppingEvidence>? evidence = null, DateTime? offerExpiresAtUtc = null) =>
        new(TelegramAnswerText.Parts(Producer, url is null ? text : text + "\nAbrir lista en DomusMind: " + url), Producer,
            ShoppingEvidence: evidence, OfferExpiresAtUtc: offerExpiresAtUtc);

    private ProposalBody? ReadOffer(TelegramShoppingProposal proposal)
    {
        var text = bodies.Read(proposal.Id, ItemPurpose, proposal.Ciphertext, proposal.ExpiresAtUtc);
        return text is null ? null : JsonSerializer.Deserialize<ProposalBody>(text);
    }

    private sealed record ProposalBody(string? Item = null, string? ListName = null,
        TelegramFamilyIntent.CreateSelfAgendaEvent? Agenda = null,
        bool ApprovesPolicy = false, int? DisclosureRevision = null, ShoppingBatch? Batch = null, ShoppingChoice? Choice = null, Guid? ConversationGrantId = null,
        Guid[]? ShownOverlaps = null, Guid[]? ParticipantIds = null,
        ChangePlan? Change = null, Guid[]? Options = null, CalendarPlanRecord? Target = null, string[]? ConflictLines = null, bool NeedsEnd = false);
}
