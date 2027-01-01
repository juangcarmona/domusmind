using System.Data.Common;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Application.Features.Chats.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DomusMind.Infrastructure.Integrations.Telegram;

/// <summary>A small shopping change is applied when it is asked for. Its answer offers Undo.</summary>
internal sealed partial class TelegramShoppingActions
{
    private async Task<TelegramProducedAnswer?> ApplyAsync(IDbContextTransaction tx, TelegramExecutionRecord execution,
        AuthorizedTelegramShopping current, ProposalBody change, Guid listId, TelegramShoppingProposal? previous, CancellationToken ct)
    {
        if (!await proposals.LockDecisionAsync(execution.FamilyId, tx.GetDbTransaction(), ct))
            return FamilyReply("Los agentes del hogar están detenidos. No he cambiado nada.");
        var applied = NewProposal(execution, current, listId, out _);
        applied.DecisionExecutionId = execution.Id;
        var answer = change.Batch is null ? await CreateListAsync(execution, current, applied, change.ListName!, ct)
            : await CommitShoppingBatchAsync(execution, current, applied, change, ct);
        if (applied.ShoppingResult is null) return answer;
        if (previous is not null)
        {
            previous.DecisionExecutionId = execution.Id;
            previous.Ciphertext = null;
        }
        db.Set<TelegramShoppingProposal>().Add(applied);
        await db.SaveChangesAsync(ct);
        if (await authority.CurrentAsync(execution, false, ct) is null) return null;
        await tx.CommitAsync(ct);
        if (previous is not null) bodies.Forget(previous.Id);
        // The screens that have this list open read it again, as after a change on the web.
        openLists?.Publish(applied.ListId);
        return answer;
    }

    private async Task<TelegramProducedAnswer> CreateListAsync(TelegramExecutionRecord execution, AuthorizedTelegramShopping current,
        TelegramShoppingProposal proposal, string name, CancellationToken ct)
    {
        var created = await listWriter.CreateListAsync(execution.FamilyId, name, "shopping", current.Binding.UserId, ct);
        proposal.ListId = created.ListId;
        proposal.ShoppingResult = Created;
        return ListCreated(execution, created.ListId, created.Name);
    }

    /// <summary>A lost database answer can hide a change that was applied. It is told and never made again.</summary>
    private async Task<TelegramProducedAnswer?> RecoverAppliedAsync(TelegramExecutionRecord execution,
        Func<Task<TelegramProducedAnswer?>> change, CancellationToken ct)
    {
        try { return await change(); }
        catch (ListException ex) when (ex.Code == ListErrorCode.AccessDenied)
        {
            return FamilyReply("No tienes permiso para hacer ese cambio.");
        }
        catch (Exception error) when (error is DbException or IOException or TimeoutException)
        {
            db.ChangeTracker.Clear();
            if (await db.Set<TelegramShoppingProposal>().AsNoTracking().SingleOrDefaultAsync(row =>
                row.OriginExecutionId == execution.Id && row.DecisionExecutionId == execution.Id, ct) is not { } applied) throw;
            openLists?.Publish(applied.ListId);
            return applied.ShoppingResult == Created
                ? ListCreated(execution, applied.ListId, await ShoppingListNameAsync(applied.FamilyId, applied.ListId, ct))
                : await RecoverShoppingBatchAsync(execution, applied, ct);
        }
        finally { db.ChangeTracker.Clear(); }
    }
}
