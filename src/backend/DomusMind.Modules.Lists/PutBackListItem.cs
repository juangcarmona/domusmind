using DomusMind.Modules.Family.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Lists.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Lists;

/// <summary>Undoes the removal of an item. It has no endpoint: only a flow that kept the removed item asks for it.</summary>
internal static class PutBackListItem
{
    internal sealed record Command(Guid ListId, RemovedListItem Item, Guid RequestedByUserId) : ICommand<bool>;

    internal sealed class Handler(ListsDbContext db, IEventLogWriter events, IFamilyAuthorizationService authorization, IHouseholdReader household)
        : ICommandHandler<Command, bool>
    {
        public async Task<bool> Handle(Command command, CancellationToken cancellationToken)
        {
            var id = ListId.From(command.ListId);
            var list = await db.Set<SharedList>().Include(row => row.Items).SingleOrDefaultAsync(row => row.Id == id, cancellationToken)
                ?? throw new ListException(ListErrorCode.ListNotFound, "Shared list not found.");
            if (!await authorization.CanAccessFamilyAsync(command.RequestedByUserId, list.FamilyId.Value, cancellationToken))
                throw new ListException(ListErrorCode.AccessDenied, "Access to this family is denied.");
            await household.RequireWriteAsync(list, command.RequestedByUserId, cancellationToken);
            list.RequireActive();

            var (item, now) = (command.Item, DateTime.UtcNow);
            var restored = ListItem.PutBack(ListItemId.From(item.Id), ListItemName.Create(item.Name), item.Quantity, item.Note, item.Order,
                item.Checked, item.Importance, item.DueDate, item.Reminder, item.Repeat, item.RepeatSetOn, item.AreaId, item.TargetMemberId, now, item.CreatedByMemberId);
            list.PutBack(restored, now);
            // The item brings its own key, so it has to be marked as new.
            db.Entry(restored).State = EntityState.Added;
            await events.WriteAsync([list], cancellationToken);
            list.ClearDomainEvents();
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
