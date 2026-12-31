using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Lists.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using static DomusMind.Application.Features.Chats.Telegram.TelegramFamilyIntent;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed partial class TelegramShoppingActions
{
    private const int ShoppingChoiceLimit = 5;

    private sealed record ShoppingTarget(Guid Id, string Name, string? Quantity = null, string? Note = null, int Order = 0);
    private sealed record ShoppingBatch(string? RequestedList, TelegramShoppingProduct[] Products, ShoppingTarget?[]? Targets = null, string Change = "add", TelegramOwlCompletion? Owl = null, Guid? ConversationGrantId = null, bool ShowFirst = false);
    private sealed record ShoppingChoice(int? ProductIndex, ShoppingTarget[] Options);

    private async Task<TelegramProducedAnswer?> PlanShoppingAsync(TelegramExecutionRecord execution,
        AuthorizedTelegramShopping proof, TelegramFamilyIntent intent, Guid conversationGrantId, bool showFirst, CancellationToken ct)
    {
        var batch = intent switch
        {
            AddShoppingProducts add => new ShoppingBatch(add.ListName, add.Items, ConversationGrantId: conversationGrantId, ShowFirst: showFirst),
            PurchaseShoppingProducts purchase => new ShoppingBatch(purchase.ListName,
                purchase.Items.Select(name => new TelegramShoppingProduct(name)).ToArray(), new ShoppingTarget?[purchase.Items.Length], purchase.Change,
                ConversationGrantId: conversationGrantId, ShowFirst: showFirst),
            _ => throw new InvalidOperationException("Unsupported shopping intent."),
        };
        if (batch.Products.Length is < 1 or > 5 || batch.Products.Any(p => !ValidName(p.Name.Trim(), ListLimits.ItemNameMaxLength)
            || p.Quantity?.Length > 100 || p.Note?.Length > 500)
            || batch.Products.Sum(p => Product(p).Length) > 2200)
            return FamilyReply("Indica hasta cinco productos por separado, con una cantidad y una nota breves si hacen falta.");

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var current = await LockAndCheckAsync(execution, proof, ct);
        if (current is null) return null;
        if (!TelegramShoppingAuthority.CanChangeShoppingProducts(current.Pairing) && !current.ActorIsManager)
            return FamilyReply("Una persona gestora debe confirmar la ampliación de las acciones de compra en este grupo.");
        return await OfferShoppingAsync(tx, execution, current, batch, null, null, ct);
    }

    private async Task<TelegramProducedAnswer?> OfferShoppingAsync(IDbContextTransaction tx, TelegramExecutionRecord execution,
        AuthorizedTelegramShopping current, ShoppingBatch batch, Guid? listId, TelegramShoppingProposal? previous, CancellationToken ct)
    {
        var mayPreview = true;
        if (batch.ConversationGrantId is { } grantId)
        {
            if (readAuthority is null || await readAuthority.AuthorizeAsync(grantId, execution.BindingId, ct) is not
                { Grant.AllowInference: true } access || !access.Scope.Allows("Lists")) return null;
        }
        else if (!TelegramShoppingAuthority.CanChangeShoppingProducts(current.Pairing))
        {
            // Before expansion, the existing Lists read grant determines what a preview can disclose.
            if ((await ShoppingPreviewScopesAsync(execution, ct)).Length == 0) mayPreview = false;
        }

        var available = await FindShoppingAsync(execution.FamilyId, ct, name: listId is null ? batch.RequestedList : null,
            allowed: mayPreview ? null : [], only: listId, take: ShoppingChoiceLimit + 1);
        if (available.Count == 0)
            return FamilyReply("No encuentro esa lista de compra entre las listas compartidas disponibles. Indica su nombre o pide crear una.")
                with { Owl = listId is not null && batch.Owl is { } hint ? hint with { Outcome = "target_unavailable" } : null };
        if (available.Count > ShoppingChoiceLimit)
            return FamilyReply("Hay varias listas posibles. Incluye el nombre exacto de la lista en tu petición.");
        if (available.Count > 1)
        {
            var options = available.Select(list => new ShoppingTarget(list.Id, list.Name,
                Note: $"{list.ItemCount} productos · {list.Id.ToString("N")[..8]}")).ToArray();
            return await ShoppingChoicesAsync(tx, execution, current, batch, Guid.Empty, null, options, previous, ct);
        }

        var chosen = available[0];
        if (batch.Targets is { } targets)
        {
            var list = await shopping.GetAsync(execution.FamilyId, chosen.Id, ListsSession(), ct)
                ?? throw new InvalidOperationException("The chosen shopping list is no longer available.");
            for (var index = 0; index < targets.Length; index++)
            {
                if (targets[index] is not null) continue;
                var name = batch.Products[index].Name.Trim();
                var named = list.Items.Where(item => item.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).ToArray();
                if (batch.Change == Unmark && named.Any(item => item.Checked)) named = [.. named.Where(item => item.Checked)];
                var matches = named.OrderBy(item => item.Order).Take(ShoppingChoiceLimit + 1).Select(Target).ToArray();
                if (matches.Length == 0)
                {
                    var unused = list.Items.Where(item => (batch.Change == Remove || item.Checked == (batch.Change == Unmark)) && targets.All(p => p?.Id != item.Id))
                        .OrderBy(item => item.Order).Take(ShoppingChoiceLimit + 1).Select(Target).ToArray();
                    if (unused.Length is > 0 and <= ShoppingChoiceLimit)
                        return await ShoppingChoicesAsync(tx, execution, current, batch, chosen.Id, index, unused, previous, ct);
                    return FamilyReply($"No encuentro «{SingleLine(name)}» en «{SingleLine(chosen.Name)}». Indica el nombre exacto del producto.");
                }
                if (matches.Length > ShoppingChoiceLimit)
                    return FamilyReply($"Hay demasiadas coincidencias para «{SingleLine(name)}». Distingue los productos en la lista.");
                if (matches.Length > 1)
                    return await ShoppingChoicesAsync(tx, execution, current, batch, chosen.Id, index, matches, previous, ct);
                targets[index] = matches[0];
            }
            if (targets.Select(p => p!.Id).Distinct().Count() != targets.Length)
                return FamilyReply("La petición identifica el mismo producto más de una vez. Indica cada producto una sola vez.");
        }

        var expand = !TelegramShoppingAuthority.CanChangeShoppingProducts(current.Pairing);
        if (expand && !execution.IsFamilyPolicyRequest)
        {
            var producing = await db.Set<TelegramExecutionRecord>().SingleAsync(row => row.Id == execution.Id, ct);
            producing.IsFamilyPolicyRequest = true;
        }

        var fields = batch.Targets is null ? batch.Products : batch.Targets.Select(p => new TelegramShoppingProduct(p!.Name, p.Quantity, p.Note)).ToArray();
        var preview = string.Join("\n", fields.Select(p => "• " + Product(p)));
        if (preview.Length > 2350) return FamilyReply("Esta selección es demasiado larga para una sola propuesta. Pide menos productos.");
        if (!expand && !batch.ShowFirst)
            return await ApplyAsync(tx, execution, current, new(ListName: chosen.Name, Batch: batch, Owl: batch.Owl), chosen.Id, previous, ct);
        var (_, expires) = await RecordOfferAsync(tx, execution, current, chosen.Id,
            new(ListName: chosen.Name, ApprovesPolicy: expand, DisclosureRevision: expand ? TelegramShoppingAuthority.CurrentFamilyActionDisclosure : null,
                Batch: batch, Owl: batch.Owl), ct, previous);
        var wording = Wording(batch.Change);
        var question = $"¿{wording.Question} «{SingleLine(chosen.Name)}»?\n" + preview;
        if (expand)
            question += "\nLa autorización del grupo incluirá crear listas, añadir productos, quitarlos, marcarlos como comprados y añadir planes propios. La compra se cambia al momento y se puede deshacer; un plan se confirma antes.";
        var label = expand ? "Activar y " + char.ToLowerInvariant(wording.Button[0]) + wording.Button.Split(' ')[0][1..] : wording.Button;
        return FamilyReply(question, expires: expires, evidence: [new(chosen.Id, chosen.Name, RequiresListsRead: expand)],
            buttons: [Option(execution, label, "y"), Option(execution, "Cancelar", "x")]);
    }

    private async Task<TelegramProducedAnswer?> ResolveShoppingChoiceAsync(TelegramExecutionRecord execution,
        AuthorizedTelegramShopping proof, TelegramShoppingProposal snapshot, ProposalBody offer, string reply, CancellationToken ct)
    {
        if (offer.Choice is not { } choice) return null;
        if (reply.Length != 1 || reply[0] < '1' || reply[0] - '1' >= choice.Options.Length)
            return FamilyReply("Elige una opción en el mensaje anterior o pulsa «Cancelar».");

        var chosen = choice.Options[reply[0] - '1'];
        if (offer.Batch is not { } batch) return null;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var current = await LockAndCheckAsync(execution, proof, ct);
        if (current is null) return null;
        var pending = await db.Set<TelegramShoppingProposal>().SingleAsync(p => p.Id == snapshot.Id, ct);
        if (!pending.BelongsTo(execution, current.Binding) || pending.DecisionExecutionId is not null
            || pending.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime) return null;
        if (choice.ProductIndex is { } index) batch.Targets![index] = chosen;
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

    private async Task<TelegramReadScope[]> ShoppingPreviewScopesAsync(TelegramExecutionRecord execution, CancellationToken ct, bool verifyAuthority = false)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var grants = await db.Set<TelegramReadGrantRecord>().AsNoTracking().Where(grant =>
            grant.PairingId == execution.PairingId && grant.FamilyId == execution.FamilyId && grant.PairingGeneration == execution.PairingGeneration
            && grant.RevokedAtUtc == null).ToListAsync(ct);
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

    private const string Unmark = "unmark";
    private const string Remove = "remove";

    private static (string Question, string Button, string Done, string Undone) Wording(string change) => change switch
    {
        "mark" => ("Marco como comprados en", "Marcar comprados", "Comprados en", "Vuelven a estar pendientes en"),
        Unmark => ("Dejo otra vez como pendientes en", "Dejar pendientes", "Pendientes otra vez en", "Vuelven a estar comprados en"),
        Remove => ("Quito de", "Quitar productos", "Quitados de", "Vuelven a estar en"),
        _ => ("Añado a", "Añadir productos", "Añadidos en", "Ya no están en"),
    };

    private static ShoppingTarget Target(ShoppingListItemSnapshot item) => new(item.Id, item.Name, item.Quantity, item.Note, item.Order);
    private static bool SameTarget(ShoppingListItemSnapshot item, ShoppingTarget target) => item.Id == target.Id
        && item.Name == target.Name && item.Quantity == target.Quantity && item.Note == target.Note;
    private static string Product(TelegramShoppingProduct item) => $"«{SingleLine(item.Name)}»"
        + (item.Quantity is null ? "" : $" · {SingleLine(item.Quantity)}")
        + (item.Note is null ? "" : $" · {SingleLine(item.Note)}");

}
