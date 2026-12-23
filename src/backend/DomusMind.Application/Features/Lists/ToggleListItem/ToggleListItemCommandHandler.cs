using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Lists;
using DomusMind.Domain.Lists;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Lists.ToggleListItem;

public sealed class ToggleListItemCommandHandler
    : ICommandHandler<ToggleListItemCommand, ToggleListItemResponse>
{
    private readonly IDomusMindDbContext _dbContext;
    private readonly IEventLogWriter _eventLogWriter;
    private readonly IFamilyAuthorizationService _authorizationService;

    public ToggleListItemCommandHandler(
        IDomusMindDbContext dbContext,
        IEventLogWriter eventLogWriter,
        IFamilyAuthorizationService authorizationService)
    {
        _dbContext = dbContext;
        _eventLogWriter = eventLogWriter;
        _authorizationService = authorizationService;
    }

    public async Task<ToggleListItemResponse> Handle(
        ToggleListItemCommand command,
        CancellationToken cancellationToken)
    {
        var listId = ListId.From(command.ListId);

        var list = await _dbContext.Set<SharedList>()
            .Include(l => l.Items)
            .SingleOrDefaultAsync(l => l.Id == listId, cancellationToken);

        if (list is null)
            throw new ListException(ListErrorCode.ListNotFound, "Shared list not found.");

        var canAccess = await _authorizationService.CanAccessFamilyAsync(
            command.RequestedByUserId, list.FamilyId.Value, cancellationToken);

        if (!canAccess)
            throw new ListException(ListErrorCode.AccessDenied, "Access to this family is denied.");

        var itemId = ListItemId.From(command.ItemId);
        var item = list.Items.SingleOrDefault(value => value.Id == itemId)
            ?? throw new ListException(ListErrorCode.ItemNotFound, "Item not found in this list.");

        if (command.Checked is null || item.Checked != command.Checked)
        {
            item = list.ToggleItem(itemId, null, DateTime.UtcNow);
            await _eventLogWriter.WriteAsync([list], cancellationToken);
            list.ClearDomainEvents();
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return new ToggleListItemResponse(
            itemId.Value,
            item.Checked,
            list.UncheckedCount);
    }
}
