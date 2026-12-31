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
            proposal.ListId, batch.Purchase?.Select(p => p!.Id).ToArray(), ct);

        var list = await shopping.GetAsync(execution.FamilyId, proposal.ListId, ListsSession(), ct);
        if (list is null || list.Name != offer.ListName)
            return FamilyReply("La lista cambió o ya no está disponible. Pide una nueva propuesta.");
        if (batch.Purchase is { } targets)
        {
            if (targets.Any(target => !list.Items.Any(item => SameTarget(item, target!))))
                return FamilyReply("Algún producto cambió o desapareció. Pide una nueva propuesta.");
            foreach (var target in targets)
            {
                await listWriter.SetItemCheckedAsync(proposal.ListId, target!.Id, true, current.Binding.UserId, ct);
            }
            proposal.ShoppingItemIds = targets.Select(target => target!.Id).ToArray();
            proposal.ShoppingResult = Purchased;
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
            proposal.ShoppingResult = "added";
        }
        proposal.AddedItemId = proposal.ShoppingItemIds[0];
        // A product that was already marked is not part of what can be undone.
        await RecordUndoAsync(proposal, batch.Purchase is null ? proposal.ShoppingItemIds
            : proposal.ShoppingItemIds.Where(id => list.Items.Any(item => item.Id == id && !item.Checked)), ct);
        return await RecoverShoppingBatchAsync(execution, proposal, ct);
    }

    private async Task<TelegramProducedAnswer?> RecoverShoppingBatchAsync(TelegramExecutionRecord execution, TelegramShoppingProposal proposal, CancellationToken ct)
    {
        var list = await shopping.GetAsync(proposal.FamilyId, proposal.ListId, ListsSession(), ct);
        if (list is null || proposal.ShoppingItemIds is not { Length: > 0 } ids) return null;
        var purchased = proposal.ShoppingResult == Purchased;
        var affected = list.Items.Where(item => ids.Contains(item.Id) && (!purchased || item.Checked)).ToArray();
        var text = affected.Length == ids.Length
            ? (purchased ? "Comprados" : "Añadidos") + $" en «{SingleLine(list.Name)}»:\n"
                + string.Join("\n", affected.OrderBy(item => item.Order).Select(item => "• " + Product(new(item.Name, item.Quantity))))
            : "La compra se actualizó, pero algún producto cambió después. Abre la lista para ver lo que hay ahora.";
        return FamilyReply(text, evidence: [new(proposal.ListId, list.Name,
            ItemIds: affected.Length == ids.Length ? ids : null, Purchased: purchased)], 
            buttons: proposal.UndoItemIds is { Length: > 0 } ? UndoAnd(execution, OpenLink("Abrir lista", ListUrl(proposal.ListId)))
                : OpenLink("Abrir lista", ListUrl(proposal.ListId)));
    }
}
