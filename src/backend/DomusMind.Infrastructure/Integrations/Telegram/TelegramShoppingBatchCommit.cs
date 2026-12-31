using System.Text.Json;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Lists.Contracts;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed partial class TelegramShoppingActions
{
    private async Task<TelegramProducedAnswer?> CommitShoppingBatchAsync(TelegramExecutionRecord execution,
        AuthorizedTelegramShopping current, TelegramShoppingProposal proposal, ProposalBody offer, CancellationToken ct)
    {
        var batch = offer.Batch!;
        await shopping.LockAsync(ListsSession() ?? throw new InvalidOperationException("A shopping batch needs an open transaction."),
            proposal.ListId, batch.Targets?.Select(p => p!.Id).ToArray(), ct);

        var list = await shopping.GetAsync(execution.FamilyId, proposal.ListId, ListsSession(), ct);
        if (list is null || list.Name != offer.ListName)
            return FamilyReply("La lista cambió o ya no está disponible. Pide una nueva propuesta.");
        if (batch.Targets is { } targets)
        {
            if (targets.Any(target => !list.Items.Any(item => SameTarget(item, target!))))
                return FamilyReply("Algún producto cambió o desapareció. Pide una nueva propuesta.");
            var removed = new List<RemovedListItem>(targets.Length);
            foreach (var target in targets)
            {
                if (batch.Change == Remove) removed.Add(await listWriter.RemoveItemAsync(proposal.ListId, target!.Id, current.Binding.UserId, ct));
                else await listWriter.SetItemCheckedAsync(proposal.ListId, target!.Id, batch.Change != Unmark, current.Binding.UserId, ct);
            }
            proposal.ShoppingItemIds = targets.Select(target => target!.Id).ToArray();
            if (batch.Change == Remove) proposal.UndoRemoved = JsonSerializer.Serialize(removed);
        }
        else
        {
            var ids = new List<Guid>(batch.Products.Length);
            foreach (var product in batch.Products)
            {
                var added = await listWriter.AddItemAsync(proposal.ListId, product.Name, product.Quantity, product.Note,
                    current.Binding.PersonId, current.Binding.UserId, execution.FamilyId, ct);
                ids.Add(added.ItemId);
            }
            proposal.ShoppingItemIds = ids.ToArray();
        }
        proposal.ShoppingResult = ResultOf(batch.Change);
        proposal.AddedItemId = proposal.ShoppingItemIds[0];
        // A product that was already as asked is not part of what can be undone.
        await RecordUndoAsync(proposal, batch.Targets is null ? proposal.ShoppingItemIds
            : proposal.ShoppingItemIds.Where(id => list.Items.Any(item => item.Id == id && item.Checked == (batch.Change == Unmark))), ct);
        return await RecoverShoppingBatchAsync(execution, proposal, ct);
    }

    private async Task<TelegramProducedAnswer?> RecoverShoppingBatchAsync(TelegramExecutionRecord execution, TelegramShoppingProposal proposal, CancellationToken ct)
    {
        var list = await shopping.GetAsync(proposal.FamilyId, proposal.ListId, ListsSession(), ct);
        if (list is null || proposal.ShoppingItemIds is not { Length: > 0 } ids) return null;
        var purchased = proposal.ShoppingResult == ResultOf("mark");
        var removed = Removed(proposal);
        var affected = removed is not null ? removed.Select(item => (item.Order, item.Name, item.Quantity)).ToArray()
            : list.Items.Where(item => ids.Contains(item.Id) && (!purchased || item.Checked)).Select(item => (item.Order, item.Name, item.Quantity)).ToArray();
        var text = affected.Length == ids.Length
            ? $"{Wording(ChangeOf(proposal.ShoppingResult!)).Done} «{SingleLine(list.Name)}»:\n"
                + string.Join("\n", affected.OrderBy(item => item.Order).Select(item => "• " + Product(new(item.Name, item.Quantity))))
            : "La compra se actualizó, pero algún producto cambió después. Abre la lista para ver lo que hay ahora.";
        return FamilyReply(text, evidence: [new(proposal.ListId, list.Name,
            ItemIds: affected.Length == ids.Length && removed is null ? ids : null, Purchased: purchased)],
            buttons: proposal.UndoItemIds is { Length: > 0 } || removed is not null ? UndoAnd(execution, OpenLink("Abrir lista", ListUrl(proposal.ListId)))
                : OpenLink("Abrir lista", ListUrl(proposal.ListId)));
    }
}
