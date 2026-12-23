using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using static DomusMind.Application.Features.Chats.Telegram.TelegramFamilyIntent;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed partial class TelegramShoppingActions
{
    private const int ShoppingChoiceLimit = 5;
    private static readonly TimeSpan ShoppingContextLifetime = TimeSpan.FromMinutes(30);

    private sealed record ShoppingTarget(Guid Id, string Name, string? Quantity = null, string? Note = null, int Order = 0);
    private sealed record ShoppingBatch(string? RequestedList, TelegramShoppingProduct[] Products, ShoppingTarget?[]? Purchase = null, TelegramOwlCompletion? Owl = null);
    private sealed record ShoppingChoice(int? ProductIndex, ShoppingTarget[] Options);

    public Task<bool> IsOwlShoppingResultAsync(Guid origin, CancellationToken ct) =>
        owlReceipts?.IsShoppingReplyAsync(origin, ct) ?? Task.FromResult(false);

    public Task<bool> IsRecentShoppingResultAsync(Guid origin, CancellationToken ct) =>
        db.Set<TelegramShoppingProposal>().AnyAsync(p => p.DecisionExecutionId == origin
            && p.IsFamilyAction && p.ShoppingResult != null
            && p.ExpiresAtUtc > clock.GetUtcNow().UtcDateTime.AddMinutes(-20), ct);

    private async Task<Guid?> RecentShoppingListAsync(TelegramExecutionRecord execution, Guid? origin, CancellationToken ct)
    {
        var cutoff = clock.GetUtcNow().UtcDateTime - ShoppingContextLifetime;
        var id = await (from proposal in db.Set<TelegramShoppingProposal>().AsNoTracking()
            join decision in db.Set<TelegramExecutionRecord>().AsNoTracking() on proposal.DecisionExecutionId equals decision.Id
            where proposal.IsFamilyAction && proposal.ShoppingResult != null && decision.ReceivedAtUtc >= cutoff
                && decision.PairingId == execution.PairingId && decision.PairingGeneration == execution.PairingGeneration
                && decision.StreamEpoch == execution.StreamEpoch && decision.BindingId == execution.BindingId
                && decision.BindingRevision == execution.BindingRevision && decision.GrantRevision == execution.GrantRevision
                && (origin == null || decision.Id == origin)
            orderby decision.ReceivedAtUtc descending, decision.UpdateId descending
            select (Guid?)proposal.ListId).FirstOrDefaultAsync(ct);
        return id is { } known && await ShoppingLists(execution.FamilyId).AnyAsync(list => list.Id == ListId.From(known), ct)
            ? id : null;
    }

    private async Task<TelegramProducedAnswer?> PlanShoppingAsync(TelegramExecutionRecord execution,
        AuthorizedTelegramShopping proof, TelegramFamilyIntent intent, string sourceText, Guid? replyContext, CancellationToken ct, Guid? previousId = null, TelegramOwlCompletion? owlTurn = null, bool preferExplicit = false)
    {
        var batch = intent switch
        {
            AddShoppingProducts add => new ShoppingBatch(add.ListName, add.Items, Owl: owlTurn),
            PurchaseShoppingProducts purchase => new ShoppingBatch(purchase.ListName,
                purchase.Items.Select(name => new TelegramShoppingProduct(name)).ToArray(), new ShoppingTarget?[purchase.Items.Length], owlTurn),
            _ => throw new InvalidOperationException("Unsupported shopping intent."),
        };
        if (batch.Products.Length is < 1 or > 5 || batch.Products.Any(p => !ValidName(p.Name.Trim(), ListItemName.MaxLength)
            || p.Quantity?.Length > 100 || p.Note?.Length > 500 || !OneProduct(p.Name)
            || p.Quantity is not null && !sourceText.Contains(p.Quantity, StringComparison.OrdinalIgnoreCase)
            || p.Note is not null && !sourceText.Contains(p.Note, StringComparison.OrdinalIgnoreCase))
            || batch.Products.Sum(p => Product(p).Length) > 2200)
            return FamilyReply("Indica hasta cinco productos por separado, con una cantidad y una nota breves si hacen falta.");

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var current = await LockAndCheckAsync(execution, proof, ct);
        if (current is null) return null;
        if (!TelegramShoppingAuthority.CanChangeShoppingProducts(current.Pairing) && !current.ActorIsManager)
            return FamilyReply("Una persona gestora debe confirmar la ampliación de las acciones de compra en este grupo.");
        var previous = previousId is { } id
            ? await db.Set<TelegramShoppingProposal>().SingleOrDefaultAsync(p => p.Id == id, ct) : null;
        if (previousId is not null && (previous is null || !previous.BelongsTo(execution, current.Binding)
            || previous.DecisionExecutionId is not null || previous.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime)) return null;
        var context = batch.RequestedList is null || previous is not null && !preferExplicit ? replyContext : null;
        return await OfferShoppingAsync(tx, execution, current, batch, context, previous, ct);
    }

    private async Task<TelegramProducedAnswer?> OfferShoppingAsync(IDbContextTransaction tx, TelegramExecutionRecord execution,
        AuthorizedTelegramShopping current, ShoppingBatch batch, Guid? listId, TelegramShoppingProposal? previous, CancellationToken ct)
    {
        var lists = ShoppingLists(execution.FamilyId, listId is null ? batch.RequestedList : null);
        if (!TelegramShoppingAuthority.CanChangeShoppingProducts(current.Pairing))
        {
            // Before expansion, the existing Lists read grant determines what a preview can disclose.
            var grantScopes = await ShoppingPreviewScopesAsync(execution, ct);
            if (!grantScopes.Any(scope => scope.AllSharedResources))
            {
                var allowed = grantScopes.SelectMany(scope => scope.ResourceIds).Select(ListId.From).Distinct().ToArray();
                lists = lists.Where(list => allowed.Contains(list.Id));
            }
        }

        if (listId is { } selected)
            lists = lists.Where(list => list.Id == ListId.From(selected));
        var available = await lists.OrderBy(list => list.Id).Take(ShoppingChoiceLimit + 1)
            .Select(list => new { list.Id, Name = list.Name.Value, Count = list.Items.Count }).ToListAsync(ct);
        if (available.Count == 0)
            return FamilyReply("No encuentro esa lista de compra entre las listas compartidas disponibles. Indica su nombre o pide crear una.")
                with { Owl = listId is not null && batch.Owl is { } hint ? hint with { Outcome = "target_unavailable" } : null };
        if (available.Count > ShoppingChoiceLimit)
            return FamilyReply("Hay varias listas posibles. Incluye el nombre exacto de la lista en tu petición.");
        if (available.Count > 1)
        {
            var options = available.Select(list => new ShoppingTarget(list.Id.Value, list.Name,
                Note: $"{list.Count} productos · {list.Id.Value.ToString("N")[..8]}")).ToArray();
            return await ShoppingChoicesAsync(tx, execution, current, batch, Guid.Empty, null, options, previous, ct);
        }

        var chosen = available[0];
        if (batch.Purchase is { } purchase)
        {
            var list = await lists.AsNoTracking().Include(l => l.Items).SingleAsync(l => l.Id == chosen.Id, ct);
            for (var index = 0; index < purchase.Length; index++)
            {
                if (purchase[index] is not null) continue;
                var name = batch.Products[index].Name.Trim();
                var matches = list.Items.Where(item => item.Name.Value.Equals(name, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(item => item.Order).Take(ShoppingChoiceLimit + 1).Select(Target).ToArray();
                if (matches.Length == 0)
                {
                    var unused = list.Items.Where(item => !item.Checked && purchase.All(p => p?.Id != item.Id.Value))
                        .OrderBy(item => item.Order).Take(ShoppingChoiceLimit + 1).Select(Target).ToArray();
                    if (unused.Length is > 0 and <= ShoppingChoiceLimit)
                        return await ShoppingChoicesAsync(tx, execution, current, batch, chosen.Id.Value, index, unused, previous, ct);
                    return FamilyReply($"No encuentro «{SingleLine(name)}» en «{SingleLine(chosen.Name)}». Indica el nombre exacto del producto.");
                }
                if (matches.Length > ShoppingChoiceLimit)
                    return FamilyReply($"Hay demasiadas coincidencias para «{SingleLine(name)}». Distingue los productos en la lista.");
                if (matches.Length > 1)
                    return await ShoppingChoicesAsync(tx, execution, current, batch, chosen.Id.Value, index, matches, previous, ct);
                purchase[index] = matches[0];
            }
            if (purchase.Select(p => p!.Id).Distinct().Count() != purchase.Length)
                return FamilyReply("La petición identifica el mismo producto más de una vez. Indica cada producto una sola vez.");
        }

        var expand = !TelegramShoppingAuthority.CanChangeShoppingProducts(current.Pairing);
        if (expand && !execution.IsFamilyPolicyRequest)
        {
            var producing = await db.Set<TelegramExecutionRecord>().SingleAsync(row => row.Id == execution.Id, ct);
            producing.IsFamilyPolicyRequest = true;
        }

        var fields = batch.Purchase is null ? batch.Products : batch.Purchase.Select(p => new TelegramShoppingProduct(p!.Name, p.Quantity, p.Note)).ToArray();
        var preview = string.Join("\n", fields.Select(p => "• " + Product(p)));
        if (preview.Length > 2350) return FamilyReply("Esta selección es demasiado larga para una sola propuesta. Pide menos productos.");
        var (_, expires) = await RecordOfferAsync(tx, execution, current, chosen.Id.Value,
            new(ListName: chosen.Name, ApprovesPolicy: expand, DisclosureRevision: expand ? TelegramShoppingAuthority.CurrentFamilyActionDisclosure : null,
                Batch: batch, Owl: batch.Owl), ct, previous);
        var adding = batch.Purchase is null;
        var question = (adding ? "¿Añado a" : "¿Marco como comprados en") + $" «{SingleLine(chosen.Name)}»?\n" + preview;
        if (expand)
            question += "\nLa autorización del grupo incluirá crear listas, añadir productos, marcarlos como comprados y añadir planes propios. Cada acción requiere confirmación.";
        var label = adding ? (expand ? "Activar y añadir" : "Añadir productos") : (expand ? "Activar y marcar" : "Marcar comprados");
        return FamilyReply(question, expires: expires, evidence: [new(chosen.Id.Value, chosen.Name, RequiresListsRead: expand)],
            buttons: [Option(execution, label, "y"), Option(execution, "Cancelar", "x")]);
    }

    private async Task<TelegramProducedAnswer?> ResolveShoppingChoiceAsync(TelegramExecutionRecord execution,
        AuthorizedTelegramShopping proof, TelegramShoppingProposal snapshot, ProposalBody offer, string reply, CancellationToken ct)
    {
        if (offer.Choice is not { } choice) return null;
        if (reply.Length != 1 || reply[0] < '1' || reply[0] - '1' >= choice.Options.Length)
            return FamilyReply("Elige una opción en el mensaje anterior o pulsa «Cancelar».");

        var chosen = choice.Options[reply[0] - '1'];
        if (offer.OwlPendingRead is { } pendingRead && offer.Owl is { } read)
            return await ResolveOwlReadChoiceAsync(execution, proof, snapshot.Id, read, chosen, pendingRead, ct);
        if (offer.OwlTopicChoice && offer.Owl is { } turn && offer.ShoppingRequestText is { } request)
            return await ProduceOwlAsync(execution, proof, request, execution.SourceSentAtUtc, null, ct,
                new TelegramOwlChoice(turn.TurnId, chosen.Id), snapshot.Id);
        if (offer.ShoppingRequestText is { } original)
        {
            var intent = await familyActions!.PlanAsync(proof, execution.Id, original, execution.SourceSentAtUtc, ct,
                shoppingOnly: true, hasCurrentShoppingList: true);
            var refreshed = await authority.CurrentAsync(execution, true, ct);
            if (refreshed is null) return null;
            return intent is AddShoppingProducts or PurchaseShoppingProducts
                ? await PlanShoppingAsync(execution, refreshed, intent, original, chosen.Id, ct, snapshot.Id)
                : FamilyReply(TelegramFamilyActionPlanning.Explain(intent));
        }
        if (offer.Batch is not { } batch) return null;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var current = await LockAndCheckAsync(execution, proof, ct);
        if (current is null) return null;
        var pending = await db.Set<TelegramShoppingProposal>().SingleAsync(p => p.Id == snapshot.Id, ct);
        if (!pending.BelongsTo(execution, current.Binding) || pending.DecisionExecutionId is not null
            || pending.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime) return null;
        if (choice.ProductIndex is { } index) batch.Purchase![index] = chosen;
        var listId = choice.ProductIndex is null ? chosen.Id : pending.ListId;
        return await OfferShoppingAsync(tx, execution, current, batch, listId, pending, ct);
    }

    private async Task<TelegramProducedAnswer> ShoppingChoicesAsync(IDbContextTransaction tx, TelegramExecutionRecord execution,
        AuthorizedTelegramShopping current, ShoppingBatch? batch, Guid listId, int? index, ShoppingTarget[] options,
        TelegramShoppingProposal? previous, CancellationToken ct, string? request = null)
    {
        var (_, expires) = await RecordOfferAsync(tx, execution, current, listId,
            new(Batch: batch, Choice: new(index, options), ShoppingRequestText: request, Owl: batch?.Owl), ct, previous);
        var question = index is { } product ? $"¿Qué producto corresponde a «{SingleLine(batch!.Products[product].Name)}»?"
            : "¿En qué lista de compra?";
        var lines = options.Select((option, i) => $"{i + 1}. {ButtonTitle(option.Name)}"
            + (option.Quantity is null ? "" : $" · {ButtonTitle(option.Quantity)}")
            + (option.Note is null ? "" : $" · {ButtonTitle(option.Note)}")
            + (index is null ? "" : $" · posición {option.Order + 1}")).ToArray();
        return FamilyReply(question + "\n" + string.Join("\n", lines), expires: expires,
            evidence: listId == Guid.Empty ? options.Select(o => new TelegramShoppingEvidence(o.Id, o.Name,
                RequiresListsRead: !TelegramShoppingAuthority.CanChangeShoppingProducts(current.Pairing))).ToArray()
                : [new(listId, null, RequiresListsRead: !TelegramShoppingAuthority.CanChangeShoppingProducts(current.Pairing))],
            buttons: [.. options.Select((o, i) => Option(execution, $"{i + 1}. {ButtonTitle(o.Name)}", $"{i + 1}")),
                Option(execution, "Cancelar", "x")]);
    }

    private async Task<TelegramProducedAnswer?> AskForShoppingListAsync(TelegramExecutionRecord execution,
        AuthorizedTelegramShopping proof, string text, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var current = await LockAndCheckAsync(execution, proof, ct);
        if (current is null) return null;
        var lists = ShoppingLists(execution.FamilyId);
        if (!TelegramShoppingAuthority.CanChangeShoppingProducts(current.Pairing))
        {
            var scopes = await ShoppingPreviewScopesAsync(execution, ct);
            if (!scopes.Any(scope => scope.AllSharedResources))
            {
                var ids = scopes.SelectMany(scope => scope.ResourceIds).Select(ListId.From).Distinct().ToArray();
                lists = lists.Where(list => ids.Contains(list.Id));
            }
        }
        var available = await lists.OrderBy(list => list.Id).Take(ShoppingChoiceLimit + 1)
            .Select(list => new { list.Id, Name = list.Name.Value, Count = list.Items.Count }).ToListAsync(ct);
        if (available.Count == 0) return FamilyReply("No hay listas de compra compartidas disponibles. Puedes pedir crear una.");
        if (available.Count > ShoppingChoiceLimit) return FamilyReply("Incluye en la petición el nombre exacto de la lista.");
        return await ShoppingChoicesAsync(tx, execution, current, null, Guid.Empty, null,
            available.Select(list => new ShoppingTarget(list.Id.Value, list.Name,
                Note: $"{list.Count} productos · {list.Id.Value.ToString("N")[..8]}")).ToArray(), null, ct, text);
    }

    private async Task<TelegramReadScope[]> ShoppingPreviewScopesAsync(TelegramExecutionRecord execution, CancellationToken ct, bool verifyAuthority = false)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var grants = await db.Set<TelegramReadGrantRecord>().AsNoTracking().Where(grant =>
            grant.PairingId == execution.PairingId && grant.FamilyId == execution.FamilyId && grant.PairingGeneration == execution.PairingGeneration
            && grant.RevokedAtUtc == null && (grant.ExpiresAtUtc == null || grant.ExpiresAtUtc > now)).ToListAsync(ct);
        var scopes = new List<TelegramReadScope>();
        foreach (var grant in grants)
        {
            if (TelegramReadScope.Parse(grant) is not { } scope || !scope.Allows("Lists")) continue;
            if (!verifyAuthority || readAuthority is not null
                && await readAuthority.AuthorizeAsync(grant.Id, execution.BindingId, ct) is { } current
                && current.Pairing.EvidenceEpoch == execution.StreamEpoch && current.Grant.Revision == grant.Revision)
                scopes.Add(scope);
        }
        return scopes.ToArray();
    }

    private static bool Covers(TelegramReadScope scope, Guid listId) => scope.AllSharedResources || scope.ResourceIds.Contains(listId);

    private static ShoppingTarget Target(ListItem item) => new(item.Id.Value, item.Name.Value, item.Quantity, item.Note, item.Order);
    private static bool SameTarget(ListItem item, ShoppingTarget target) => item.Id.Value == target.Id
        && item.Name.Value == target.Name && item.Quantity == target.Quantity && item.Note == target.Note;
    private static string Product(TelegramShoppingProduct item) => $"«{SingleLine(item.Name)}»"
        + (item.Quantity is null ? "" : $" · {SingleLine(item.Quantity)}")
        + (item.Note is null ? "" : $" · {SingleLine(item.Note)}");
    private static bool OneProduct(string name) =>
        !System.Text.RegularExpressions.Regex.IsMatch(name, @"[,;]|\b(?:y|e|o|u)\b",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
}
