using System.Data.Common;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Application.Features.Lists;
using DomusMind.Application.Features.Lists.AddItemToList;
using DomusMind.Application.Features.Lists.CreateList;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed partial class TelegramShoppingActions(DomusMindDbContext db, TelegramShoppingAuthority authority,
    TelegramStreamStore streams, TelegramProcessIdentity process, ITelegramTransientBodies bodies,
    ICommandDispatcher commands, ITelegramPublicLinks links, TimeProvider clock,
    TelegramFamilyActionPlanning? familyActions = null, TelegramReadAuthority? readAuthority = null,
    ITelegramOwlCoordinator? owl = null, TelegramOwlReceipts? owlReceipts = null, TelegramAudienceContext? readContext = null) : ITelegramShoppingActions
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
            return await ProduceFamilyActionAsync(execution, proof, original, ct);
        var request = TelegramShoppingRequest.Parse(original, proof.Pairing.BotUsername);
        if (request is null) return null;
        return request.Code is null ? await OfferAsync(execution, proof, request, ct)
            : await DecideAsync(execution, proof, request.Code, request.Cancel, ct);
    }

    private async Task<TelegramProducedAnswer?> OfferAsync(TelegramExecutionRecord execution, AuthorizedTelegramShopping proof,
        TelegramShoppingRequest request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var current = await LockAndCheckAsync(execution, proof, ct);
        if (current is null) return null;
        var lists = ShoppingLists(execution.FamilyId);
        if (request.List is not null)
        {
            if (request.List.Length is 0 or > ListName.MaxLength)
                return Reply("El nombre de la lista no es válido.");
            var name = ListName.Create(request.List);
            lists = lists.Where(x => x.Name == name);
        }
        var matches = await lists.OrderBy(x => x.Id).Take(2)
            .Select(x => new { x.Id, Name = x.Name.Value }).ToListAsync(ct);
        if (matches.Count != 1)
        {
            var options = await ShoppingLists(execution.FamilyId).OrderBy(x => x.Id).Take(11)
                .Select(x => new { x.Id, Name = x.Name.Value }).ToListAsync(ct);
            if (options.Count == 0) return Reply("No hay listas de compra compartidas activas.");
            var labels = string.Join("\n", options.Take(10).Select(option => "• " + SingleLine(option.Name)));
            var more = options.Count > 10 ? "\nConsulta las restantes en DomusMind." : "";
            return Reply($"Elige una lista de compra por su nombre exacto. Si hay nombres repetidos, distingue las listas en DomusMind.\n"
                + labels + more + $"\nEscribe: @{proof.Pairing.BotUsername} añade leche a \"Compra semanal\"",
                evidence: options.Take(10).Select(option => new TelegramShoppingEvidence(option.Id.Value, option.Name)).ToArray());
        }
        var list = matches[0];
        var item = request.Item!;
        var (code, expires) = await RecordOfferAsync(tx, execution, current, list.Id.Value, new(item, list.Name), ct);

        return Reply($"Propuesta: añadir «{item}» a «{SingleLine(list.Name)}».\n"
            + $"Tu confirmación, válida durante 10 minutos: @{proof.Pairing.BotUsername} confirma compra {code}\n"
            + $"Para cancelarla: @{proof.Pairing.BotUsername} cancela compra {code}",
            evidence: [new(list.Id.Value, list.Name, expires)]);
    }

    private async Task<(string Code, DateTime Expires)> RecordOfferAsync(IDbContextTransaction tx, TelegramExecutionRecord execution,
        AuthorizedTelegramShopping current, Guid listId, ProposalBody body, CancellationToken ct,
        TelegramShoppingProposal? previousPrompt = null)
    {
        var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(8));
        var proposal = new TelegramShoppingProposal
        {
            Id = Guid.NewGuid(), OriginExecutionId = execution.Id, PairingId = execution.PairingId,
            FamilyId = execution.FamilyId, BotId = execution.BotId, ChatId = execution.ChatId,
            PairingGeneration = execution.PairingGeneration, ConsentRevision = execution.GrantRevision,
            StreamEpoch = execution.StreamEpoch, BindingId = current.Binding.Id, BindingRevision = current.Binding.Revision,
            UserId = current.Binding.UserId, PersonId = current.Binding.PersonId, ListId = listId,
            IsFamilyAction = execution.IsFamilyAction,
            CodeDigest = Digest(code), ExpiresAtUtc = clock.GetUtcNow().UtcDateTime.AddMinutes(10),
        };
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

    private async Task<TelegramProducedAnswer?> DecideAsync(TelegramExecutionRecord execution, AuthorizedTelegramShopping proof,
        string? code, bool cancel, CancellationToken ct, Guid? origin = null)
    {
        var digest = code is null ? null : Digest(code);
        try
        {
            return await CommitDecisionAsync(execution, proof, digest, origin, cancel, ct);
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
            if (proposal.ShoppingResult is "added" or "purchased") return await RecoverShoppingBatchAsync(proposal, ct);
            if (proposal.CreatedPlanId is not null) return await RecoverAgendaAsync(proposal, ct);
            if (proposal.IsFamilyAction)
                return proposal.ListId == Guid.Empty ? FamilyReply("La propuesta se canceló.")
                    : ListCreated(proposal.ListId, (await ShoppingLists(proposal.FamilyId)
                        .Where(x => x.Id == ListId.From(proposal.ListId)).Select(x => x.Name).SingleOrDefaultAsync(ct))?.Value);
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
        if (origin is not null && (proposal.DecisionExecutionId is not null || proposal.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime)) return null;
        if (proposal.DecisionExecutionId is not null) return proposal.IsFamilyAction
            ? FamilyReply("Ese código ya se usó. Revisa el resultado en DomusMind.") : Reply(AlreadyUsed);
        if (proposal.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime) return Reply(InvalidProposal);

        var deliveryAuthority = execution;
        var proposed = ReadOffer(proposal);
        string? owlResourceName = null;
        TelegramProducedAnswer? answer;
        if (cancel)
        {
            answer = proposal.IsFamilyAction ? FamilyReply("Cancelado.") : Reply("La propuesta se canceló.");
        }
        else
        {
            if (proposed is null || proposed.Clarification is not null || proposed.Choice is not null
                || proposed.ApprovesPolicy != execution.IsFamilyPolicyRequest) return Reply(InvalidProposal);
            if (proposed.ApprovesPolicy)
            {
                if (!current.ActorIsManager) return Reply(InvalidProposal);
                if (proposed.Batch is not null && !(await ShoppingPreviewScopesAsync(execution, ct))
                    .Any(scope => Covers(scope, proposal.ListId))) return null;
                await commands.Dispatch(new SetTelegramShoppingConsentCommand(execution.FamilyId, current.Binding.UserId,
                    new(execution.PairingId, execution.PairingGeneration, execution.GrantRevision, true,
                        FamilyActions: true, DisclosureRevision: proposed.DisclosureRevision
                            ?? TelegramShoppingAuthority.ListAndPlanDisclosure),
                    HonorLegacyOffer: proposed.DisclosureRevision is null), ct);
                deliveryAuthority = await db.Set<TelegramExecutionRecord>().SingleAsync(item => item.Id == execution.Id, ct);
                deliveryAuthority.GrantRevision++;
                deliveryAuthority.IsFamilyPolicyRequest = false;
            }
            if (proposed.Agenda is { } agenda && proposal.IsFamilyAction)
            {
                answer = await CreateAgendaAsync(execution, current, proposal, agenda, ct);
                if (proposal.CreatedPlanId is null) return answer;
            }
            else if (proposal.IsFamilyAction && proposed.Batch is { })
            {
                if (!proposed.ApprovesPolicy && !TelegramShoppingAuthority.CanChangeShoppingProducts(current.Pairing)) return null;
                answer = await CommitShoppingBatchAsync(execution, current, proposal, proposed, ct);
                if (proposal.ShoppingResult is null) return answer;
                owlResourceName = proposed.ListName;
            }
            else if (proposal.IsFamilyAction && proposed.ListName is { } name)
            {
                var created = await commands.Dispatch(new CreateListCommand(execution.FamilyId, name,
                    "shopping", null, null, current.Binding.UserId), ct);
                proposal.ListId = created.ListId;
                proposal.ShoppingResult = "created";
                answer = ListCreated(proposal.ListId, created.Name);
                owlResourceName = created.Name;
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
        if (proposed?.Owl is { } turn && proposed.Choice is null && proposed.Clarification is null
            && owlReceipts?.Enabled == true)
            owlReceipts.Record(execution.Id, turn with
            {
                Outcome = cancel ? "canceled" : "applied",
                ResourceId = owlResourceName is not null ? proposal.ListId : null,
                ResourceName = owlResourceName,
            });
        await db.SaveChangesAsync(ct);
        var now = clock.GetUtcNow().UtcDateTime;
        if (proposal.ExpiresAtUtc <= now || await authority.CurrentAsync(deliveryAuthority, false, ct) is null
            || !await db.Set<TelegramStreamRecord>().AnyAsync(x => x.BotId == execution.BotId
                && x.OwnerId == process.Id && x.Epoch == execution.StreamEpoch && x.LeaseExpiresAtUtc > now, ct)) return null;
        await tx.CommitAsync(ct);
        bodies.Forget(proposal.Id);
        return answer;
    }

    private async Task<TelegramProducedAnswer?> AddItemAsync(TelegramExecutionRecord execution,
        AuthorizedTelegramShopping current, TelegramShoppingProposal proposal, ProposalBody proposed, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT id FROM shared_lists WHERE id = {proposal.ListId} FOR UPDATE", ct);
        var listId = ListId.From(proposal.ListId);
        var list = await ShoppingLists(execution.FamilyId).Where(x => x.Id == listId)
            .Select(x => x.Name.Value).SingleOrDefaultAsync(ct);
        if (list is null || list != proposed.ListName)
            return Reply("Esa lista de compra cambió o ya no está disponible. Pide una nueva propuesta.");
        if (proposal.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime
            || await authority.CurrentAsync(execution, false, ct) is null) return null;

        var added = await commands.Dispatch(new AddItemToListCommand(proposal.ListId, proposed.Item!, null, null,
            current.Binding.PersonId, current.Binding.UserId, execution.FamilyId), ct);
        proposal.AddedItemId = added.ItemId;
        return Reply($"Añadí «{SingleLine(added.Name)}» a «{SingleLine(list)}».", ListUrl(proposal.ListId),
            [new(proposal.ListId, list)]);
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
        var ids = evidence.Select(x => ListId.From(x.ListId)).ToArray();
        var rows = await ShoppingLists(execution.FamilyId).Where(x => ids.Contains(x.Id))
            .Select(x => new { x.Id, Name = x.Name.Value }).ToListAsync(ct);
        var names = rows.ToDictionary(x => x.Id.Value, x => x.Name);
        if (evidence.Any(x => !names.TryGetValue(x.ListId, out var name)
            || x.DisplayName is not null && x.DisplayName != name)) return false;
        if (evidence.Any(x => x.RequiresListsRead))
        {
            var scopes = await ShoppingPreviewScopesAsync(execution, ct, verifyAuthority: true);
            if (evidence.Any(x => x.RequiresListsRead && !scopes.Any(scope => Covers(scope, x.ListId)))) return false;
        }
        foreach (var item in evidence.Where(x => x.ItemIds is { Count: > 0 }))
        {
            var listId = ListId.From(item.ListId);
            var expected = item.ItemIds!.Select(ListItemId.From).ToArray();
            var present = await ShoppingLists(execution.FamilyId).Where(l => l.Id == listId).SelectMany(l => l.Items)
                .CountAsync(p => expected.Contains(p.Id) && (!item.Purchased || p.Checked), ct);
            if (present != expected.Length) return false;
        }
        return true;
    }

    private IQueryable<SharedList> ShoppingLists(Guid familyId, string? requestedName = null)
    {
        var lists = db.Set<SharedList>();
        // Keep all case-insensitive matches. A stored name is not a unique identifier.
        var candidates = requestedName is null ? lists
            : lists.FromSqlInterpolated($"SELECT * FROM shared_lists WHERE lower(name) = lower({requestedName.Trim()})");
        return candidates.ForHouseholdGroup(FamilyId.From(familyId)).OfShoppingKind().Where(x => !x.IsArchived);
    }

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
        TelegramFamilyIntent.CreateSelfAgendaEvent? Agenda = null, AgendaTimePrompt? Clarification = null,
        bool ApprovesPolicy = false, int? DisclosureRevision = null, ShoppingBatch? Batch = null, ShoppingChoice? Choice = null, string? ShoppingRequestText = null, TelegramOwlCompletion? Owl = null, bool OwlTopicChoice = false, bool? OwlPendingRead = null);

    private sealed record AgendaTimePrompt(string Text, DateTime SentAtUtc, TimeOnly First, TimeOnly Second, bool UseOwl = false);
}
