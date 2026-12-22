using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Application.Features.Lists.AddItemToList;
using DomusMind.Application.Features.Lists.ToggleListItem;
using DomusMind.Domain.Lists;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed partial class TelegramShoppingActions
{
    private async Task<TelegramProducedAnswer?> CommitShoppingBatchAsync(TelegramExecutionRecord execution,
        AuthorizedTelegramShopping current, TelegramShoppingProposal proposal, ProposalBody offer, CancellationToken ct)
    {
        var batch = offer.Batch!;
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM shared_lists WHERE id = {proposal.ListId} FOR UPDATE", ct);
        if (batch.Purchase is { } expected)
        {
            var ids = expected.Select(p => p!.Id).ToArray();
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM shared_list_items WHERE id = ANY({ids}) ORDER BY id FOR UPDATE", ct);
        }

        var list = await ShoppingLists(execution.FamilyId).AsNoTracking().Include(l => l.Items)
            .SingleOrDefaultAsync(l => l.Id == ListId.From(proposal.ListId), ct);
        if (list is null || list.Name.Value != offer.ListName)
            return FamilyReply("La lista cambió o ya no está disponible. Pide una nueva propuesta.");
        if (batch.Purchase is { } targets)
        {
            if (targets.Any(target => !list.Items.Any(item => SameTarget(item, target!))))
                return FamilyReply("Algún producto cambió o desapareció. Pide una nueva propuesta.");
            foreach (var target in targets)
            {
                await commands.Dispatch(new ToggleListItemCommand(proposal.ListId, target!.Id,
                    current.Binding.UserId, Checked: true), ct);
            }
            proposal.ShoppingItemIds = targets.Select(target => target!.Id).ToArray();
            proposal.ShoppingResult = "purchased";
        }
        else
        {
            var ids = new List<Guid>(batch.Products.Length);
            foreach (var product in batch.Products)
            {
                var added = await commands.Dispatch(new AddItemToListCommand(proposal.ListId, product.Name, product.Quantity, product.Note,
                    current.Binding.PersonId, current.Binding.UserId, execution.FamilyId), ct);
                ids.Add(added.ItemId);
            }
            proposal.ShoppingItemIds = ids.ToArray();
            proposal.ShoppingResult = "added";
        }
        proposal.AddedItemId = proposal.ShoppingItemIds[0];
        return await RecoverShoppingBatchAsync(proposal, ct);
    }

    private async Task<TelegramProducedAnswer?> RecoverShoppingBatchAsync(TelegramShoppingProposal proposal, CancellationToken ct)
    {
        var list = await ShoppingLists(proposal.FamilyId).AsNoTracking().Include(l => l.Items)
            .SingleOrDefaultAsync(l => l.Id == ListId.From(proposal.ListId), ct);
        if (list is null || proposal.ShoppingItemIds is not { Length: > 0 } ids) return null;
        var purchased = proposal.ShoppingResult == "purchased";
        var affected = list.Items.Where(item => ids.Contains(item.Id.Value) && (!purchased || item.Checked)).ToArray();
        var text = affected.Length == ids.Length
            ? (purchased ? "Comprados" : "Añadidos") + $" en «{SingleLine(list.Name.Value)}»:\n"
                + string.Join("\n", affected.OrderBy(item => item.Order).Select(item => "• " + Product(new(item.Name.Value, item.Quantity))))
            : "La compra se actualizó, pero algún producto cambió después. Abre la lista para ver lo que hay ahora.";
        return FamilyReply(text, evidence: [new(proposal.ListId, list.Name.Value,
            ItemIds: affected.Length == ids.Length ? ids : null, Purchased: purchased)], buttons: OpenLink("Abrir lista", ListUrl(proposal.ListId)));
    }
}
