using System.Data.Common;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Lists.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

/// <summary>Undoes one shopping request as a whole, and only while nobody has changed what it touched.</summary>
internal sealed partial class TelegramShoppingActions
{
    private const string Created = "created";
    private const string Purchased = "purchased";

    private IQueryable<TelegramShoppingProposal> Undoable(Guid origin) => db.Set<TelegramShoppingProposal>()
        .Where(row => row.DecisionExecutionId == origin && row.IsFamilyAction && row.UndoExecutionId == null
            && (row.ShoppingResult == Created || row.UndoItemIds != null && row.UndoItemIds.Length > 0));

    private static TelegramInlineButton[] UndoAnd(TelegramExecutionRecord execution, TelegramInlineButton[]? others) =>
        [Option(execution, "Deshacer", "u"), .. others ?? []];

    private async Task RecordUndoAsync(TelegramShoppingProposal proposal, IEnumerable<Guid> touched, CancellationToken ct)
    {
        var ids = touched.ToHashSet();
        var list = await shopping.GetAsync(proposal.FamilyId, proposal.ListId, ListsSession(), ct);
        var items = list!.Items.Where(item => ids.Contains(item.Id)).ToArray();
        proposal.UndoItemIds = [.. items.Select(item => item.Id)];
        proposal.UndoItemVersions = [.. items.Select(item => item.ChangedAtUtc)];
    }

    private async Task<TelegramProducedAnswer?> UndoAsync(TelegramExecutionRecord execution, AuthorizedTelegramShopping proof,
        Guid origin, CancellationToken ct)
    {
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            if (await LockAndCheckAsync(execution, proof, ct) is not { } current
                || await Undoable(origin).SingleOrDefaultAsync(ct) is not { } change
                || change.PairingId != execution.PairingId || change.BindingId != current.Binding.Id
                || change.PersonId != current.Binding.PersonId) return null;
            var answer = await RevertAsync(change, current, ct);
            // A refusal also uses the button: the member can ask for what they want now.
            change.UndoExecutionId = execution.Id;
            await db.SaveChangesAsync(ct);
            if (await authority.CurrentAsync(execution, false, ct) is null) return null;
            await tx.CommitAsync(ct);
            openLists?.Publish(change.ListId);
            return answer;
        }
        catch (Exception error) when (error is DbException or IOException or TimeoutException)
        {
            // The commit may have happened. It is not tried again.
            return FamilyReply("No pude verificar si se ha deshecho. Mira la lista antes de volver a pedirlo.");
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }

    private async Task<TelegramProducedAnswer> RevertAsync(TelegramShoppingProposal change, AuthorizedTelegramShopping current, CancellationToken ct)
    {
        var ids = change.UndoItemIds ?? [];
        await shopping.LockAsync(ListsSession() ?? throw new InvalidOperationException("Undo needs an open transaction."), change.ListId, ids, ct);
        var list = await shopping.GetAsync(change.FamilyId, change.ListId, ListsSession(), ct);
        if (list is null) return NotUndone("la lista ya no está disponible");
        var name = SingleLine(list.Name);
        var user = current.Binding.UserId;
        if (change.ShoppingResult == Created)
        {
            // The first version of a list is the one that the request made.
            if (list.Version != 1) return NotUndone($"la lista «{name}» ha cambiado después");
            await listWriter.DeleteListAsync(list.Id, user, ct);
            return FamilyReply($"Deshecho. He borrado la lista «{name}».");
        }

        var items = list.Items.Where(item => ids.Contains(item.Id)).OrderBy(item => item.Order).ToArray();
        if (items.FirstOrDefault(item => item.ChangedAtUtc != change.UndoItemVersions![Array.IndexOf(ids, item.Id)]) is { } changed)
            return NotUndone($"{await WhoAsync(change.FamilyId, changed, ct)} ha cambiado «{SingleLine(changed.Name)}» después");
        if (items.Length != ids.Length) return NotUndone($"algún producto ya no está en «{name}»");

        var purchased = change.ShoppingResult == Purchased;
        foreach (var item in items)
        {
            if (purchased) await listWriter.SetItemCheckedAsync(list.Id, item.Id, false, user, ct);
            else await listWriter.RemoveItemAsync(list.Id, item.Id, user, ct);
        }
        return FamilyReply($"Deshecho. {(purchased ? "Vuelven a estar pendientes" : "Ya no están")} en «{name}»:\n"
            + string.Join("\n", items.Select(item => "• " + Product(new(item.Name, item.Quantity)))),
            buttons: OpenLink("Abrir lista", ListUrl(list.Id)));
    }

    private static TelegramProducedAnswer NotUndone(string reason) => FamilyReply($"No he deshecho nada: {reason}.");

    private async Task<string> WhoAsync(Guid family, ShoppingListItemSnapshot item, CancellationToken ct) =>
        item.ChangedByMemberId is { } member && await household.FindMemberAsync(family, member, ct) is { } person
            ? SingleLine(person.DisplayName) : "alguien";
}
